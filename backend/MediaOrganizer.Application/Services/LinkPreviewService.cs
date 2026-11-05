using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Links;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Application.Services;

public interface ILinkPreviewService
{
    Task<LinkPreviewDto> GetPreviewAsync(int itemId, CancellationToken ct);
}

/// <summary>
/// v1.11 — Caso de uso de la sub-fase C: "previsualízame el link {id}".
///
/// El servicio es deliberadamente delgado: busca el item, comprueba que sea
/// un link, delega la consulta en el puerto y traduce el resultado al
/// contrato HTTP con la política pura (LinkPreviewMapper). Ni una línea sabe
/// de yt-dlp, HttpClient ni caché — eso es Infrastructure.
///
/// NO escribe en la BD: la preview es de solo lectura sobre el item
/// (decisión v1.11: los metadatos no se persisten).
/// </summary>
public class LinkPreviewService : ILinkPreviewService
{
    private readonly IUnitOfWork _uow;
    private readonly ILinkPreviewFetcher _fetcher;
    private readonly DownloadSettings _settings;

    public LinkPreviewService(
        IUnitOfWork uow, ILinkPreviewFetcher fetcher, IOptions<DownloadSettings> settings)
    {
        _uow = uow;
        _fetcher = fetcher;
        _settings = settings.Value;
    }

    public async Task<LinkPreviewDto> GetPreviewAsync(int itemId, CancellationToken ct)
    {
        var item = await _uow.Items.GetByIdAsync(itemId)
            ?? throw new NotFoundException($"No existe el elemento {itemId}.");

        // Los videos, imágenes y archivos ya se ven directamente (NO-objetivo
        // del PRD): pedir su preview es un error de programación del frontend.
        if (item.Type != ItemType.Link || string.IsNullOrWhiteSpace(item.Url))
            throw new ConflictException("Solo los links tienen previsualización.");

        // CONCEPTO: TOKENS DE CANCELACIÓN ENLAZADOS (CancellationTokenSource
        // .CreateLinkedTokenSource). QUÉ: se combinan dos motivos de corte en
        // un solo token — (a) el timeout del PRD (C9: 15 s), y (b) el ct del
        // request, que ASP.NET cancela si el usuario avanza a otro item del
        // inbox y el navegador aborta la llamada. POR QUÉ: sin esto, un
        // yt-dlp lanzado contra un sitio lento seguiría corriendo aunque nadie
        // espere ya su respuesta. Mismo patrón que el lote de fechas (v1.3).
        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(_settings.PreviewTimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);

        LinkPreviewResult result;
        try
        {
            result = await _fetcher.FetchAsync(item.Url, linked.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // C9: al vencer el timeout, ❓ — no es un fallo de la app, es un
            // sitio que tardó más de lo que el usuario debería esperar.
            result = LinkPreviewResult.Unknown;
        }

        return new LinkPreviewDto(
            LinkPreviewMapper.ToContract(result.Availability),
            result.UnavailableReason?.ToString(), // el NOMBRE del miembro viaja al frontend
            result.Source,
            result.Title,
            result.ThumbnailUrl,
            result.DurationSeconds,
            result.Channel);
    }
}
