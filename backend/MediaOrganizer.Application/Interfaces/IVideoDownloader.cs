namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// v1.2 — Puerto de salida (Clean Architecture) para el motor de descarga
/// de videos. Application define el contrato; la implementación con yt-dlp
/// (proceso externo) vive en Infrastructure. Si mañana se cambia yt-dlp por
/// otro motor, este contrato no se toca.
/// </summary>
public interface IVideoDownloader
{
    /// <summary>¿Están los ejecutables del motor disponibles? (yt-dlp + ffmpeg)</summary>
    bool MotorDisponible { get; }

    /// <summary>Descripción del problema cuando el motor no está disponible.</summary>
    string? MotivoNoDisponible { get; }

    /// <summary>
    /// Descarga el video de la URL a la carpeta destino. Reporta avance por
    /// IProgress (0..100) y se aborta con el CancellationToken. NUNCA lanza
    /// por errores de descarga: los devuelve tipificados en el resultado
    /// (el PRD trata el fallo como estado de primera clase, no excepción).
    /// </summary>
    Task<ResultadoDescarga> DescargarAsync(
        string url, string carpetaDestino, IProgress<double> progreso, CancellationToken ct);
}

/// <summary>Resultado tipificado: éxito con la ruta del archivo, o error clasificado.</summary>
public record ResultadoDescarga(
    bool Exito,
    string? RutaArchivo,
    TipoErrorDescarga? TipoError,
    string? DetalleTecnico)
{
    public static ResultadoDescarga Ok(string ruta) => new(true, ruta, null, null);
    public static ResultadoDescarga Error(TipoErrorDescarga tipo, string? detalle = null) =>
        new(false, null, tipo, detalle);
}

/// <summary>
/// Clasificación de fallos (PRD 6.2): cada tipo tiene su mensaje de usuario
/// en lenguaje simple. El mapeo texto-técnico→tipo lo hace Infrastructure.
/// </summary>
public enum TipoErrorDescarga
{
    NoEsVideo,          // "Este link no contiene un video"
    PrivadoOEliminado,  // "El contenido es privado o fue eliminado"
    RequiereLogin,      // "El contenido requiere iniciar sesión"
    NoPermitido,        // DRM: "La plataforma no permite la descarga"
    Red,                // "Falló la conexión — puedes reintentar"
    TamanoExcedido,     // supera el tope configurado
    Desconocido         // genérico
}
