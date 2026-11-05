namespace MediaOrganizer.Application.DTOs.Links;

/// <summary>
/// Text libre del cual extraer URLs (RF-09): puede ser una URL pegada,
/// varias líneas, o el contenido completo de un export .txt de WhatsApp.
/// La extracción con regex ocurre en LinkService.
/// </summary>
public record AddLinksRequest(string Text);

/// <summary>
/// v1.2 (PRD duplicados, RF-DUP03/DUP08): el resumen ahora desglosa los
/// omitidos — cuántos ya estaban sin clasificar y cuántos ya clasificados —
/// y devuelve la lista detallada para el panel expandible, con el id del
/// elemento cuando ya está en la biblioteca (para el enlace directo).
/// Nota de compatibilidad: se conserva el campo Duplicates (= total de
/// omitidos) que usaba la v1.0/1.1.
/// </summary>
public record AddLinksResponse(
    int Added,
    int Duplicates,
    List<string> Urls,
    int SkippedUnclassified,
    int SkippedClassified,
    List<SkippedLinkDto> Skipped);

/// <summary>Un link omitido por duplicado: dónde está el original.</summary>
/// <param name="Reason">"inbox" | "pendiente" | "clasificado"</param>
public record SkippedLinkDto(string Url, string Reason, int ItemId);

/// <summary>v1.2 (RF-DUP05/06): conteo previo y resultado de la limpieza.</summary>
public record DuplicatesPreviewDto(int Groups, int ToRemove);

public record DuplicatesCleanupDto(int Groups, int Removed, int DataMoved);

/// <summary>
/// v1.11 (PRD "Previsualización de links", sub-fase C): lo que se ve de un
/// link sin abrirlo. NO se persiste (decisión v1.11): se calcula al vuelo y
/// se cachea en memoria. Persistirlo daría información vieja — la
/// disponibilidad caduca sola, sin avisar.
/// </summary>
/// <param name="Availability">"available" | "unavailable" | "login_required" | "unknown"</param>
/// <param name="UnavailableReason">Nombre de DownloadErrorType cuando aplique; si no, null.</param>
/// <param name="Source">"ytdlp" | "opengraph" | "none" — de dónde salieron los metadatos.</param>
public record LinkPreviewDto(
    string Availability,
    string? UnavailableReason,
    string Source,
    string? Title,
    string? ThumbnailUrl,
    int? DurationSeconds,
    string? Channel);
