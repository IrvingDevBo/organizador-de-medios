using MediaOrganizer.Application.Interfaces;

namespace MediaOrganizer.Application.Common;

/// <summary>
/// v1.11 — POLÍTICA PURA extraída de YtDlpDownloader (§3.1 de la metodología:
/// la regla se separa de la mecánica de I/O).
///
/// QUÉ: traduce el texto de error que escupe yt-dlp a un DownloadErrorType.
/// La tabla nació en v1.2 (PRD "Descarga directa", 6.2) viviendo dentro del
/// descargador; v1.11 la necesita también para la PREVIEW de links, que
/// invoca yt-dlp sin descargar nada.
/// POR QUÉ moverla aquí: si cada llamador copiara la lista de patrones, las
/// dos copias divergirían a la primera plataforma que cambie su mensaje de
/// error, y "privado" empezaría a leerse distinto según quién preguntara.
/// Una sola tabla, dos consumidores (YtDlpDownloader y LinkPreviewFetcher).
///
/// Sin I/O: entra un string, sale un enum. Se puede probar sin red, sin
/// disco y sin yt-dlp instalado.
/// </summary>
public static class YtDlpErrorClassifier
{
    /// <summary>Mapeo de los textos de error de yt-dlp a tipos (tabla del PRD v1.2, 6.2).</summary>
    public static DownloadErrorType Classify(string text)
    {
        bool Contains(params string[] patterns) =>
            patterns.Any(p => text.Contains(p, StringComparison.OrdinalIgnoreCase));

        if (Contains("Unsupported URL", "No video formats", "no video", "Unable to extract",
                     "is not a valid URL")) return DownloadErrorType.NotAVideo;
        if (Contains("Private video", "unavailable", "has been removed", "does not exist",
                     "This post", "account has been terminated")) return DownloadErrorType.PrivateOrDeleted;
        if (Contains("login", "sign in", "cookies", "age-restricted", "age restricted",
                     "authentication")) return DownloadErrorType.LoginRequired;
        if (Contains("DRM")) return DownloadErrorType.NotAllowed;
        if (Contains("timed out", "getaddrinfo", "Temporary failure", "Connection",
                     "network", "unable to download")) return DownloadErrorType.Network;
        return DownloadErrorType.Unknown;
    }
}
