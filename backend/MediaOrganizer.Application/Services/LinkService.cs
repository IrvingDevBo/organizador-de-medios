using System.Text.RegularExpressions;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.DTOs.Links;
using MediaOrganizer.Application.Mapping;
using MediaOrganizer.Domain.Common;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface ILinkService
{
    Task<AddLinksResponse> AddLinksAsync(AddLinksRequest request);
    Task<List<MediaItemDto>> ListPendingAsync();

    // v1.2 — PRD "Links duplicados"
    Task<DuplicatesPreviewDto> CountDuplicatesAsync();
    Task<DuplicatesCleanupDto> RemoveDuplicatesAsync();

    /// <summary>Backfill de la migración: asigna NormalizedUrl a los links previos al feature.</summary>
    Task BackfillNormalizedUrlsAsync();
}

/// <summary>
/// RF-09/RF-10: ingreso de links pegados o desde un export .txt de WhatsApp.
///
/// v1.2 (PRD duplicados): el ingreso ahora normaliza cada URL (RF-DUP01),
/// descarta duplicados dentro del lote y contra TODO el sistema — inbox,
/// pendientes y clasificados, incluidos videos convertidos cuyo origen fue
/// ese link (RF-DUP02) — y devuelve el desglose para el resumen (RF-DUP03).
/// La regla es de sistema (PRD 5.3): cualquier vía de ingreso pasa por aquí,
/// y el índice UNIQUE en BD es la red de seguridad final (RF-DUP04).
/// </summary>
public partial class LinkService : ILinkService
{
    private readonly IUnitOfWork _uow;

    [GeneratedRegex(@"https?://[^\s<>""']+", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();

    public LinkService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<AddLinksResponse> AddLinksAsync(AddLinksRequest request)
    {
        // 1) Extract URLs del texto y deduplicar DENTRO del lote por la
        //    forma normalizada (RF-DUP02a): pegar dos veces el mismo link
        //    con distinto tracking cuenta como uno.
        var candidates = new List<(string Url, string Normalized)>();
        var seenInBatch = new HashSet<string>();
        var skipped = new List<SkippedLinkDto>();

        foreach (Match m in UrlRegex().Matches(request.Text))
        {
            var url = m.Value.TrimEnd('.', ',', ')', ']');
            var normalized = UrlNormalizer.Normalize(url);
            if (normalized is null) continue;
            if (!seenInBatch.Add(normalized))
            {
                // Repetido DENTRO del mismo lote: también se reporta como
                // omitido (criterio de aceptación 1: "el resumen reporta 2
                // omitidos"). ItemId 0 = el sobreviviente es de este lote.
                skipped.Add(new SkippedLinkDto(url, "batch", 0));
                continue;
            }
            candidates.Add((url, normalized));
        }

        // 2) Verify contra todo el sistema en UNA consulta (RF-DUP02b)
        var existing = await _uow.Items.GetByNormalizedUrlsAsync(
            candidates.Select(c => c.Normalized).ToList());
        var byNormalized = existing.ToDictionary(i => i.NormalizedUrl!, i => i);

        var added = 0;
        foreach (var (url, normalized) in candidates)
        {
            if (byNormalized.TryGetValue(normalized, out var existingItem))
            {
                var reason = existingItem.Status switch
                {
                    ItemStatus.Classified => "classified",
                    ItemStatus.Pending => "pending",
                    _ => "inbox"
                };
                skipped.Add(new SkippedLinkDto(url, reason, existingItem.Id));
                continue;
            }

            await _uow.Items.AddAsync(new MediaItem
            {
                Type = ItemType.Link,
                Name = url.Length > 120 ? url[..120] : url,
                Url = url,
                NormalizedUrl = normalized,
                Status = ItemStatus.Inbox,
                AddedAt = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0) await _uow.SaveChangesAsync();

        var unclassified = skipped.Count(o => o.Reason != "classified");
        var classifiedCount = skipped.Count(o => o.Reason == "classified");
        return new AddLinksResponse(
            added,
            skipped.Count,
            candidates.Select(c => c.Url).ToList(),
            unclassified,
            classifiedCount,
            skipped);
    }

    public async Task<List<MediaItemDto>> ListPendingAsync()
    {
        var pending = await _uow.Items.GetPendingLinksAsync();
        return pending.OrderBy(i => i.AddedAt).Select(i => i.ToDto()).ToList();
    }

    // ─────────────── v1.2: limpieza de duplicados (RF-DUP05/06/07) ───────────────

    /// <summary>
    /// Agrupa los links sin clasificar por URL normalizada — calculada al
    /// vuelo, para atrapar también los links previos al feature cuyo campo
    /// quedó null por colisión en el backfill.
    /// </summary>
    private async Task<List<List<MediaItem>>> GroupsDuplicatesAsync()
    {
        var links = await _uow.Items.GetUnclassifiedLinksAsync();
        return links
            .GroupBy(l => l.NormalizedUrl ?? UrlNormalizer.Normalize(l.Url) ?? l.Url ?? string.Empty)
            .Where(g => g.Count() > 1)
            .Select(g => g.OrderBy(l => l.AddedAt).ThenBy(l => l.Id).ToList())
            .ToList();
    }

    public async Task<DuplicatesPreviewDto> CountDuplicatesAsync()
    {
        var groups = await GroupsDuplicatesAsync();
        return new DuplicatesPreviewDto(groups.Count, groups.Sum(g => g.Count - 1));
    }

    public async Task<DuplicatesCleanupDto> RemoveDuplicatesAsync()
    {
        var groups = await GroupsDuplicatesAsync();
        var removed = 0;
        var moved = 0;

        foreach (var group in groups)
        {
            // Decisión (pregunta abierta 1 del PRD): se conserva el MÁS
            // ANTIGUO — el primero en llegar.
            var kept = group[0];

            foreach (var duplicate in group.Skip(1))
            {
                // RF-DUP07: si el duplicado tiene datos parciales que el
                // conservado no tiene, se trasladan en lugar de perderse.
                var dataMoved = false;
                if (kept.Description is null && duplicate.Description is not null)
                {
                    kept.Description = duplicate.Description;
                    dataMoved = true;
                }
                if (kept.Stars is null && duplicate.Stars is not null)
                {
                    kept.Stars = duplicate.Stars;
                    dataMoved = true;
                }
                if (dataMoved) moved++;

                _uow.Items.Remove(duplicate); // links: viven solo en BD, no hay archivo
                removed++;
            }

            // Completar el campo si el conservado era un legado sin valor
            kept.NormalizedUrl ??= UrlNormalizer.Normalize(kept.Url);
            _uow.Items.Update(kept);
        }

        if (removed > 0) await _uow.SaveChangesAsync();
        return new DuplicatesCleanupDto(groups.Count, removed, moved);
    }

    // ─────────────── v1.2: backfill de la migración ───────────────

    /// <summary>
    /// Corre al arrancar la app (Program.cs): asigna NormalizedUrl a los
    /// links/videos-convertidos creados ANTES del feature. Si dos items
    /// legados colisionan en la misma URL normalizada, solo el más antiguo
    /// recibe el valor (el índice UNIQUE no admite dos); el resto queda null
    /// y se resuelve con "Eliminar duplicados". Idempotente: si no hay nada
    /// que completar, no hace nada.
    /// </summary>
    public async Task BackfillNormalizedUrlsAsync()
    {
        var items = await _uow.Items.GetAllAsync();
        var pending = items
            .Where(i => i.NormalizedUrl is null && (i.Url is not null || i.SourceUrl is not null))
            .OrderBy(i => i.AddedAt).ThenBy(i => i.Id)
            .ToList();
        if (pending.Count == 0) return;

        var used = (await _uow.Items.GetExistingNormalizedUrlsAsync())
            .ToHashSet(StringComparer.Ordinal);

        var changed = false;
        foreach (var item in pending)
        {
            var normalized = UrlNormalizer.Normalize(item.Url ?? item.SourceUrl);
            if (normalized is null || !used.Add(normalized)) continue; // colisión: queda null

            item.NormalizedUrl = normalized;
            _uow.Items.Update(item);
            changed = true;
        }

        if (changed) await _uow.SaveChangesAsync();
    }
}
