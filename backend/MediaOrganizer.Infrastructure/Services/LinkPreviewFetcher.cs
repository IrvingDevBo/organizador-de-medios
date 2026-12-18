using System.Diagnostics;
using System.Text;
using System.Text.Json;
using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// v1.11 — Implementación de ILinkPreviewFetcher (PRD "Previsualización de
/// links", sub-fase C). Dos vías, en orden:
///
///  1) yt-dlp --dump-single-json --skip-download: pregunta los metadatos SIN
///     descargar el video. Da lo caro de conseguir — título real, miniatura,
///     duración y canal — y, de regalo, el diagnóstico de disponibilidad: si
///     el video está privado o borrado, yt-dlp lo dice con un error
///     distinguible. Reutiliza el mismo yt-dlp.exe de tools/ (v1.2) y la
///     misma tabla de errores (YtDlpErrorClassifier).
///  2) Open Graph: para lo que no es video (un artículo, un post). Reutiliza
///     el OpenGraphReader compartido con la fecha de publicación (v1.3).
///
/// El fallback NO es automático ante cualquier fallo: solo cuando yt-dlp "no
/// aplica" (NotAVideo, o directamente no está instalado). Si yt-dlp dice que
/// el video está privado, ese veredicto YA es la respuesta — preguntarle
/// después a Open Graph solo conseguiría la página de error de YouTube y un
/// ✅ falso.
///
/// La política (qué badge merece cada fallo) NO está aquí: está en
/// LinkPreviewMapper, que es puro. Este archivo es solo la mecánica de I/O.
/// </summary>
public class LinkPreviewFetcher : ILinkPreviewFetcher
{
    private readonly DownloadSettings _settings;
    private readonly OpenGraphReader _openGraph;

    public LinkPreviewFetcher(IOptions<DownloadSettings> settings, OpenGraphReader openGraph)
    {
        _settings = settings.Value;
        _openGraph = openGraph;
    }

    private string YtDlpPath => Path.Combine(_settings.ToolsPath, "yt-dlp.exe");

    public async Task<LinkPreviewResult> FetchAsync(string url, CancellationToken ct)
    {
        // ── Vía 1: yt-dlp metadatos ──
        if (File.Exists(YtDlpPath))
        {
            var (result, notApplicable) = await TryYtDlpAsync(url, ct);
            if (!notApplicable) return result;
        }

        // ── Vía 2: Open Graph (el link no es un video, o no hay motor) ──
        return await TryOpenGraphAsync(url, ct);
    }

    /// <summary>
    /// Devuelve (resultado, noAplica). noAplica = true significa "esta vía no
    /// sirve para este link, prueba la otra"; el resultado es entonces basura y
    /// el llamador debe ignorarlo.
    /// </summary>
    private async Task<(LinkPreviewResult Result, bool NotApplicable)> TryYtDlpAsync(
        string url, CancellationToken ct)
    {
        try
        {
            using var process = new Process
            {
                // --skip-download: solo metadatos, no baja un solo byte de video.
                // --no-playlist: si el link apunta a una lista, solo el video puntual.
                // Argumentos por separado + "--": ver la nota de SEGURIDAD en YtDlpDownloader.
                StartInfo = new ProcessStartInfo(Path.GetFullPath(YtDlpPath),
                    ["--dump-single-json", "--skip-download", "--no-warnings", "--no-playlist", "--", url])
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                }
            };

            process.Start();

            // Al cancelar (timeout del PRD C9, o el usuario que avanzó a otro
            // item), matar el proceso y su árbol: si no, queda un yt-dlp
            // huérfano consultando un sitio que ya no le importa a nadie.
            // Mismo cuidado que en el descargador (v1.2).
            await using var registration = ct.Register(() =>
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
            });

            // Leer salida y error EN PARALELO al WaitForExit: si se esperara a
            // que el proceso termine antes de leer, un JSON grande llenaría el
            // buffer de la pipe y yt-dlp se bloquearía escribiendo — abrazo
            // mortal clásico al redirigir dos flujos.
            var jsonTask = process.StandardOutput.ReadToEndAsync(ct);
            var errorTask = process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);
            var json = await jsonTask;
            var errorText = await errorTask;

            if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(json))
                return (ParseYtDlp(json), false);

            // Falló: la tabla de v1.2 dice por qué.
            var error = YtDlpErrorClassifier.Classify(errorText + json);

            // "No es un video" no es un veredicto de disponibilidad: es esta
            // vía diciendo que no le toca. Que hable Open Graph.
            if (error == DownloadErrorType.NotAVideo)
                return (LinkPreviewResult.Unknown, true);

            var (availability, reason) = LinkPreviewMapper.FromYtDlpError(error);
            return (LinkPreviewResult.Verdict(availability, reason), false);
        }
        catch (OperationCanceledException)
        {
            throw; // timeout o request abortado: lo maneja el caso de uso (C9)
        }
        catch (Exception)
        {
            // No se pudo ni lanzar el proceso (permisos, exe corrupto): que
            // lo intente Open Graph antes de rendirse.
            return (LinkPreviewResult.Unknown, true);
        }
    }

    /// <summary>Lee del JSON de yt-dlp los cuatro campos que el PRD muestra (C2).</summary>
    private static LinkPreviewResult ParseYtDlp(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string? Text(string field) =>
                root.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.String
                    ? v.GetString()
                    : null;

            // duration viene en segundos y a veces como decimal (61.5).
            int? duration = root.TryGetProperty("duration", out var d) &&
                            d.ValueKind == JsonValueKind.Number && d.TryGetDouble(out var secs)
                ? (int)Math.Round(secs)
                : null;

            // Si yt-dlp contestó con metadatos, el contenido existe: ✅.
            return new LinkPreviewResult(
                LinkAvailability.Available,
                null,
                LinkPreviewMapper.SourceYtDlp,
                Text("title"),
                Text("thumbnail"),
                duration,
                // "channel" es de YouTube; "uploader" es lo que traen TikTok y
                // el resto. El primero que exista.
                Text("channel") ?? Text("uploader"));
        }
        catch (JsonException)
        {
            // Salida inesperada: no podemos afirmar nada del link.
            return LinkPreviewResult.Unknown;
        }
    }

    private async Task<LinkPreviewResult> TryOpenGraphAsync(string url, CancellationToken ct)
    {
        var og = await _openGraph.ReadAsync(url, ct);

        // Sin respuesta: la red falló o la URL es inalcanzable. No sabemos
        // nada del link — y decir ⛔ sería acusar a un link posiblemente sano.
        if (og.StatusCode is null)
            return LinkPreviewResult.Verdict(
                LinkAvailability.Unknown,
                og.TransientFailure ? DownloadErrorType.Network : null);

        var (availability, reason) = LinkPreviewMapper.FromHttpStatus(og.StatusCode.Value);

        // Respondió mal (404, 403…): el veredicto es la respuesta, no hay tags.
        if (availability != LinkAvailability.Available)
            return LinkPreviewResult.Verdict(availability, reason);

        // v1.11 — Respondió 200… con el muro de login. Facebook e Instagram
        // lo hacen de forma sistemática, y son la mayor parte de este inbox.
        // El título delata la trampa (ver LinkPreviewMapper.LooksLikeLoginWall).
        if (LinkPreviewMapper.LooksLikeLoginWall(og.Title))
            return LinkPreviewResult.Verdict(
                LinkAvailability.LoginRequired, DownloadErrorType.LoginRequired);

        // Respondió bien pero sin tags (una página desnuda, un PDF): el link
        // vive, y eso ya es lo que el usuario quería saber. source=none
        // porque no hay metadatos que atribuirle a nadie.
        var hasTags = og.Title is not null || og.ImageUrl is not null;

        return new LinkPreviewResult(
            LinkAvailability.Available,
            null,
            hasTags ? LinkPreviewMapper.SourceOpenGraph : LinkPreviewMapper.SourceNone,
            og.Title,
            og.ImageUrl,
            null,          // Open Graph no da duración
            og.SiteName);  // lo más parecido a un "canal" que tiene una página
    }
}
