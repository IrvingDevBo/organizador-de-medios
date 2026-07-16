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
    Task<IngresarLinksResponse> IngresarAsync(IngresarLinksRequest request);
    Task<List<MediaItemDto>> ListarPendientesAsync();

    // v1.2 — PRD "Links duplicados"
    Task<DuplicadosPreviewDto> ContarDuplicadosAsync();
    Task<LimpiezaDuplicadosDto> EliminarDuplicadosAsync();

    /// <summary>Backfill de la migración: asigna UrlNormalizada a los links previos al feature.</summary>
    Task BackfillUrlsNormalizadasAsync();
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

    public async Task<IngresarLinksResponse> IngresarAsync(IngresarLinksRequest request)
    {
        // 1) Extraer URLs del texto y deduplicar DENTRO del lote por la
        //    forma normalizada (RF-DUP02a): pegar dos veces el mismo link
        //    con distinto tracking cuenta como uno.
        var candidatos = new List<(string Url, string Normalizada)>();
        var vistasEnLote = new HashSet<string>();
        var omitidos = new List<LinkOmitidoDto>();

        foreach (Match m in RegexUrl().Matches(request.Texto))
        {
            var url = m.Value.TrimEnd('.', ',', ')', ']');
            var normalizada = UrlNormalizador.Normalizar(url);
            if (normalizada is null) continue;
            if (!vistasEnLote.Add(normalizada))
            {
                // Repetido DENTRO del mismo lote: también se reporta como
                // omitido (criterio de aceptación 1: "el resumen reporta 2
                // omitidos"). ItemId 0 = el sobreviviente es de este lote.
                omitidos.Add(new LinkOmitidoDto(url, "lote", 0));
                continue;
            }
            candidatos.Add((url, normalizada));
        }

        // 2) Verificar contra todo el sistema en UNA consulta (RF-DUP02b)
        var existentes = await _uow.Items.GetPorUrlsNormalizadasAsync(
            candidatos.Select(c => c.Normalizada).ToList());
        var porNormalizada = existentes.ToDictionary(i => i.UrlNormalizada!, i => i);

        var agregados = 0;
        foreach (var (url, normalizada) in candidatos)
        {
            if (porNormalizada.TryGetValue(normalizada, out var existente))
            {
                var motivo = existente.Estado switch
                {
                    EstadoItem.Clasificado => "clasificado",
                    EstadoItem.Pendiente => "pendiente",
                    _ => "inbox"
                };
                omitidos.Add(new LinkOmitidoDto(url, motivo, existente.Id));
                continue;
            }

            await _uow.Items.AddAsync(new MediaItem
            {
                Tipo = TipoItem.Link,
                Nombre = url.Length > 120 ? url[..120] : url,
                Url = url,
                UrlNormalizada = normalizada,
                Estado = EstadoItem.Inbox,
                FechaIngreso = DateTime.UtcNow
            });
            agregados++;
        }

        if (agregados > 0) await _uow.SaveChangesAsync();

        var sinClasificar = omitidos.Count(o => o.Motivo != "clasificado");
        var clasificados = omitidos.Count(o => o.Motivo == "clasificado");
        return new IngresarLinksResponse(
            agregados,
            omitidos.Count,
            candidatos.Select(c => c.Url).ToList(),
            sinClasificar,
            clasificados,
            omitidos);
    }

    public async Task<List<MediaItemDto>> ListarPendientesAsync()
    {
        var pendientes = await _uow.Items.GetLinksPendientesAsync();
        return pendientes.OrderBy(i => i.FechaIngreso).Select(i => i.ToDto()).ToList();
    }

    // ─────────────── v1.2: limpieza de duplicados (RF-DUP05/06/07) ───────────────

    /// <summary>
    /// Agrupa los links sin clasificar por URL normalizada — calculada al
    /// vuelo, para atrapar también los links previos al feature cuyo campo
    /// quedó null por colisión en el backfill.
    /// </summary>
    private async Task<List<List<MediaItem>>> GruposDuplicadosAsync()
    {
        var links = await _uow.Items.GetLinksSinClasificarAsync();
        return links
            .GroupBy(l => l.UrlNormalizada ?? UrlNormalizador.Normalizar(l.Url) ?? l.Url ?? string.Empty)
            .Where(g => g.Count() > 1)
            .Select(g => g.OrderBy(l => l.FechaIngreso).ThenBy(l => l.Id).ToList())
            .ToList();
    }

    public async Task<DuplicadosPreviewDto> ContarDuplicadosAsync()
    {
        var grupos = await GruposDuplicadosAsync();
        return new DuplicadosPreviewDto(grupos.Count, grupos.Sum(g => g.Count - 1));
    }

    public async Task<LimpiezaDuplicadosDto> EliminarDuplicadosAsync()
    {
        var grupos = await GruposDuplicadosAsync();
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
                if (conservado.Descripcion is null && duplicado.Descripcion is not null)
                {
                    conservado.Descripcion = duplicado.Descripcion;
                    huboTraslado = true;
                }
                if (conservado.Estrellas is null && duplicado.Estrellas is not null)
                {
                    conservado.Estrellas = duplicado.Estrellas;
                    huboTraslado = true;
                }
                if (huboTraslado) trasladados++;

                _uow.Items.Remove(duplicado); // links: viven solo en BD, no hay archivo
                eliminados++;
            }

            // Completar el campo si el conservado era un legado sin valor
            conservado.UrlNormalizada ??= UrlNormalizador.Normalizar(conservado.Url);
            _uow.Items.Update(conservado);
        }

        if (eliminados > 0) await _uow.SaveChangesAsync();
        return new LimpiezaDuplicadosDto(grupos.Count, eliminados, trasladados);
    }

    // ─────────────── v1.2: backfill de la migración ───────────────

    /// <summary>
    /// Corre al arrancar la app (Program.cs): asigna UrlNormalizada a los
    /// links/videos-convertidos creados ANTES del feature. Si dos items
    /// legados colisionan en la misma URL normalizada, solo el más antiguo
    /// recibe el valor (el índice UNIQUE no admite dos); el resto queda null
    /// y se resuelve con "Eliminar duplicados". Idempotente: si no hay nada
    /// que completar, no hace nada.
    /// </summary>
    public async Task BackfillUrlsNormalizadasAsync()
    {
        var items = await _uow.Items.GetAllAsync();
        var pendientes = items
            .Where(i => i.UrlNormalizada is null && (i.Url is not null || i.UrlOrigen is not null))
            .OrderBy(i => i.FechaIngreso).ThenBy(i => i.Id)
            .ToList();
        if (pendientes.Count == 0) return;

        var usadas = (await _uow.Items.GetUrlsNormalizadasExistentesAsync())
            .ToHashSet(StringComparer.Ordinal);

        var huboCambios = false;
        foreach (var item in pendientes)
        {
            var normalizada = UrlNormalizador.Normalizar(item.Url ?? item.UrlOrigen);
            if (normalizada is null || !usadas.Add(normalizada)) continue; // colisión: queda null

            item.UrlNormalizada = normalizada;
            _uow.Items.Update(item);
            huboCambios = true;
        }

        if (huboCambios) await _uow.SaveChangesAsync();
    }
}
