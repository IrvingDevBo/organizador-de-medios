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
    bool EngineAvailable { get; }

    /// <summary>Descripción del problema cuando el motor no está disponible.</summary>
    string? UnavailableReason { get; }

    /// <summary>
    /// Descarga el video de la URL a la carpeta destino. Reporta avance por
    /// IProgress (0..100) y se aborta con el CancellationToken. NUNCA lanza
    /// por errores de descarga: los devuelve tipificados en el resultado
    /// (el PRD trata el fallo como estado de primera clase, no excepción).
    /// </summary>
    Task<DownloadResult> DownloadAsync(
        string url, string targetFolder, IProgress<double> progress, CancellationToken ct);
}

/// <summary>Result tipificado: éxito con la ruta del archivo, o error clasificado.</summary>
public record DownloadResult(
    bool Success,
    string? FilePath,
    DownloadErrorType? ErrorType,
    string? TechnicalDetail)
{
    public static DownloadResult Ok(string path) => new(true, path, null, null);
    public static DownloadResult Error(DownloadErrorType type, string? detail = null) =>
        new(false, null, type, detail);
}

/// <summary>
/// Clasificación de fallos (PRD 6.2): cada tipo tiene su mensaje de usuario
/// en lenguaje simple. El mapeo texto-técnico→tipo lo hace Infrastructure.
/// El nombre del miembro viaja al frontend en DownloadStatusDto.ErrorType.
/// </summary>
public enum DownloadErrorType
{
    NotAVideo,          // "Este link no contiene un video"
    PrivateOrDeleted,   // "El contenido es privado o fue eliminado"
    LoginRequired,      // "El contenido requiere iniciar sesión"
    NotAllowed,         // DRM: "La plataforma no permite la descarga"
    Network,            // "Falló la conexión — puedes reintentar"
    SizeExceeded,       // supera el tope configurado
    Unknown             // genérico
}
