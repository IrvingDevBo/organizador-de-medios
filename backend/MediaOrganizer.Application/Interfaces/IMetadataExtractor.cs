namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// v1.3 — Puerto de salida (Clean Architecture) para extraer metadatos de
/// una URL SIN descargar el contenido (PRD "Fecha de publicación").
/// Application define el contrato; la implementación (yt-dlp en modo
/// metadatos + respaldo Open Graph) vive en Infrastructure.
/// </summary>
public interface IMetadataExtractor
{
    /// <summary>
    /// Intenta obtener la fecha de publicación de la URL. NUNCA lanza por
    /// errores de extracción: los devuelve tipificados (igual que el
    /// descargador). Distingue "no hay fecha" (definitivo) de "falló la red"
    /// (reintentable) para no reintentar a ciegas (RF-FP07).
    /// </summary>
    Task<MetadataResult> GetDateAsync(string url, CancellationToken ct);
}

public enum MetadataStatus
{
    Fetched,      // se encontró la fecha
    WithoutDate,  // la consulta funcionó pero no hay fecha → marcar consultado
    Failed        // error transitorio (red/timeout) → reintentable, no marcar
}

/// <param name="Source">"yt-dlp" | "opengraph" — de dónde salió (traza/depuración).</param>
public record MetadataResult(MetadataStatus Status, DateTime? Date, string? Source)
{
    public static MetadataResult Ok(DateTime date, string source) =>
        new(MetadataStatus.Fetched, date, source);
    public static readonly MetadataResult WithoutDate = new(MetadataStatus.WithoutDate, null, null);
    public static readonly MetadataResult Failed = new(MetadataStatus.Failed, null, null);
}
