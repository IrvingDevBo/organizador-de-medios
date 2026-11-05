using MediaOrganizer.Application.Common;

namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// v1.11 — Puerto de salida (Clean Architecture) para previsualizar una URL
/// SIN abrirla ni descargar nada. Application define el contrato; la
/// implementación (yt-dlp en modo metadatos + respaldo Open Graph, con caché
/// en memoria) vive en Infrastructure.
///
/// Es el mismo patrón que IVideoDownloader (v1.2) e IMetadataExtractor
/// (v1.3): Application pide "previsualízame esta URL" y no sabe — ni le
/// importa — que detrás hay un proceso externo y un HttpClient.
/// </summary>
public interface ILinkPreviewFetcher
{
    /// <summary>
    /// Previsualiza la URL. NUNCA lanza por errores de consulta: los devuelve
    /// tipificados en el resultado (misma regla que el descargador y el
    /// extractor de metadatos — el fallo es un estado de primera clase, no
    /// una excepción: que un link esté muerto es información, no un error del
    /// programa).
    /// </summary>
    Task<LinkPreviewResult> FetchAsync(string url, CancellationToken ct);
}

/// <summary>
/// Resultado tipificado de la preview. Los campos de metadatos son nullables
/// porque casi siempre falta alguno: un artículo no tiene duración, un post
/// sin Open Graph no tiene miniatura, y un link caído no tiene nada salvo su
/// veredicto.
/// </summary>
public record LinkPreviewResult(
    LinkAvailability Availability,
    DownloadErrorType? UnavailableReason,
    string Source,
    string? Title,
    string? ThumbnailUrl,
    int? DurationSeconds,
    string? Channel)
{
    /// <summary>Sin datos y sin veredicto: no se pudo determinar nada (❓).</summary>
    public static readonly LinkPreviewResult Unknown = new(
        LinkAvailability.Unknown, null, LinkPreviewMapper.SourceNone, null, null, null, null);

    /// <summary>Veredicto sin metadatos: el link respondió algo concluyente pero no dio datos.</summary>
    public static LinkPreviewResult Verdict(LinkAvailability availability, DownloadErrorType? reason) =>
        new(availability, reason, LinkPreviewMapper.SourceNone, null, null, null, null);
}
