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
    Obtenida,  // se encontró la fecha
    WithoutDate,  // la consulta funcionó pero no hay fecha → marcar consultado
    Fallo      // error transitorio (red/timeout) → reintentable, no marcar
}

/// <param name="Source">"yt-dlp" | "opengraph" — de dónde salió (traza/depuración).</param>
public record MetadataResult(MetadataStatus Status, DateTime? Fecha, string? Source)
{
    public static MetadataResult Ok(DateTime fecha, string fuente) =>
        new(MetadataStatus.Obtenida, fecha, fuente);
    public static readonly MetadataResult WithoutDate = new(MetadataStatus.WithoutDate, null, null);
    public static readonly MetadataResult Fallo = new(MetadataStatus.Fallo, null, null);
}
