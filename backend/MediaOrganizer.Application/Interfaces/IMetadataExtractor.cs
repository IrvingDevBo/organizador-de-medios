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
    Task<ResultadoMetadatos> ObtenerFechaAsync(string url, CancellationToken ct);
}

public enum EstadoMetadatos
{
    Obtenida,  // se encontró la fecha
    SinFecha,  // la consulta funcionó pero no hay fecha → marcar consultado
    Fallo      // error transitorio (red/timeout) → reintentable, no marcar
}

/// <param name="Fuente">"yt-dlp" | "opengraph" — de dónde salió (traza/depuración).</param>
public record ResultadoMetadatos(EstadoMetadatos Estado, DateTime? Fecha, string? Fuente)
{
    public static ResultadoMetadatos Ok(DateTime fecha, string fuente) =>
        new(EstadoMetadatos.Obtenida, fecha, fuente);
    public static readonly ResultadoMetadatos SinFecha = new(EstadoMetadatos.SinFecha, null, null);
    public static readonly ResultadoMetadatos Fallo = new(EstadoMetadatos.Fallo, null, null);
}
