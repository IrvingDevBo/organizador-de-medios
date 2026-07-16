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
    private static partial Regex RegexUrl();

    public LinkService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<AddLinksResponse> AddLinksAsync(AddLinksRequest request)
    {
        // 1) Extract URLs del texto y deduplicar DENTRO del lote por la
        //    forma normalizada (RF-DUP02a): pegar dos veces el mismo link
        //    con distinto tracking cuenta como uno.
        var candidatos = new List<(string Url, string Normalizada)>();
        var vistasEnLote = new HashSet<string>();
        var omitidos = new List<SkippedLinkDto>();

        foreach (Match m in RegexUrl().Matches(request.Text))
        {
            var url = m.Value.TrimEnd('.', ',', ')', ']');
            var normalizada = UrlNormalizer.Normalize(url);
            if (normalizada is null) continue;
            if (!vistasEnLote.Add(normalizada))
            {
                // Repetido DENTRO del mismo lote: también se reporta como
                // omitido (criterio de aceptación 1: "el resumen reporta 2
                // omitidos"). ItemId 0 = el sobreviviente es de este lote.
                omitidos.Add(new SkippedLinkDto(url, "lote", 0));
                continue;
            }
            candidatos.Add((url, normalizada));
        }

        // 2) Verify contra todo el sistema en UNA consulta (RF-DUP02b)
        var existentes = await _uow.Items.GetByNormalizedUrlsAsync(
            candidatos.Select(c => c.Normalizada).ToList());
        var porNormalizada = existentes.ToDictionary(i => i.NormalizedUrl!, i => i);

        var agregados = 0;
        foreach (var (url, normalizada) in candidatos)
        {
            if (porNormalizada.TryGetValue(normalizada, out var existente))
            {
                var motivo = existente.Status switch
                {
                    ItemStatus.Classified => "clasificado",
                    ItemStatus.Pending => "pendiente",
                    _ => "inbox"
                };
                omitidos.Add(new SkippedLinkDto(url, motivo, existente.Id));
                continue;
            }

            await _uow.Items.AddAsync(new MediaItem
            {
                Type = ItemType.Link,
                Name = url.Length > 120 ? url[..120] : url,
                Url = url,
                NormalizedUrl = normalizada,
                Status = ItemStatus.Inbox,
                AddedAt = DateTime.UtcNow
            });
            agregados++;
        }

        if (agregados > 0) await _uow.SaveChangesAsync();

        var sinClasificar = omitidos.Count(o => o.Reason != "clasificado");
        var clasificados = omitidos.Count(o => o.Reason == "clasificado");
        return new AddLinksResponse(
            agregados,
            omitidos.Count,
            candidatos.Select(c => c.Url).ToList(),
            sinClasificar,
            clasificados,
            omitidos);
    }

    public async Task<List<MediaItemDto>> ListPendingAsync()
    {
        var pendientes = await _uow.Items.GetPendingLinksAsync();
        return pendientes.OrderBy(i => i.AddedAt).Select(i => i.ToDto()).ToList();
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
        var grupos = await GroupsDuplicatesAsync();
        return new DuplicatesPreviewDto(grupos.Count, grupos.Sum(g => g.Count - 1));
    }

    public async Task<DuplicatesCleanupDto> RemoveDuplicatesAsync()
    {
        var grupos = await GroupsDuplicatesAsync();
        var eliminados = 0;
        var trasladados = 0;

        foreach (var grupo in grupos)
        {
            // Decisión (pregunta abierta 1 del PRD): se conserva el MÁS
            // ANTIGUO — el primero en llegar.
            var conservado = grupo[0];

            foreach (var duplicado in grupo.Skip(1))
            {
                // RF-DUP07: si el duplicado tiene datos parciales que el
                // conservado no tiene, se trasladan en lugar de perderse.
                var huboTraslado = false;
                if (conservado.Description is null && duplicado.Description is not null)
                {
                    conservado.Description = duplicado.Description;
                    huboTraslado = true;
                }
                if (conservado.Stars is null && duplicado.Stars is not null)
                {
                    conservado.Stars = duplicado.Stars;
                    huboTraslado = true;
                }
                if (huboTraslado) trasladados++;

                _uow.Items.Remove(duplicado); // links: viven solo en BD, no hay archivo
                eliminados++;
            }

            // Completar el campo si el conservado era un legado sin valor
            conservado.NormalizedUrl ??= UrlNormalizer.Normalize(conservado.Url);
            _uow.Items.Update(conservado);
        }

        if (eliminados > 0) await _uow.SaveChangesAsync();
        return new DuplicatesCleanupDto(grupos.Count, eliminados, trasladados);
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
        var pendientes = items
            .Where(i => i.NormalizedUrl is null && (i.Url is not null || i.SourceUrl is not null))
            .OrderBy(i => i.AddedAt).ThenBy(i => i.Id)
            .ToList();
        if (pendientes.Count == 0) return;

        var usadas = (await _uow.Items.GetExistingNormalizedUrlsAsync())
            .ToHashSet(StringComparer.Ordinal);

        var huboCambios = false;
        foreach (var item in pendientes)
        {
            var normalizada = UrlNormalizer.Normalize(item.Url ?? item.SourceUrl);
            if (normalizada is null || !usadas.Add(normalizada)) continue; // colisión: queda null

            item.NormalizedUrl = normalizada;
            _uow.Items.Update(item);
            huboCambios = true;
        }

        if (huboCambios) await _uow.SaveChangesAsync();
    }
}
