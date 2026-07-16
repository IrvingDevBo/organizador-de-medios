using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// v1.2 — Implementación de IVideoDownloader con yt-dlp (PRD 6.1).
///
/// CONCEPTO: invocar un PROCESO EXTERNO desde .NET (System.Diagnostics.Process).
/// QUÉ: yt-dlp.exe es un programa aparte (vive en la carpeta tools/ del
/// proyecto, decisión consultada: sin tocar el sistema). Se lanza con
/// argumentos, se lee su salida estándar EN VIVO para el progreso
/// ("[download]  43.2% ...") y su salida de error para clasificar fallos.
/// POR QUÉ yt-dlp: estándar de facto, soporta cientos de plataformas y
/// reporta errores distinguibles — exactamente lo que pide el PRD, que
/// asume que la descarga FALLARÁ con frecuencia en algunos sitios y trata
/// el fallo como estado de primera clase.
/// </summary>
public partial class YtDlpDownloader : IVideoDownloader
{
    private readonly DownloadSettings _settings;

    [GeneratedRegex(@"\[download\]\s+([\d.]+)%")]
    private static partial Regex ProgressRegex();

    public YtDlpDownloader(IOptions<DownloadSettings> settings)
    {
        _settings = settings.Value;
    }

    private string YtDlpPath => Path.Combine(_settings.ToolsPath, "yt-dlp.exe");
    private string FfmpegPath => Path.Combine(_settings.ToolsPath, "ffmpeg.exe");

    public bool EngineAvailable => File.Exists(YtDlpPath) && File.Exists(FfmpegPath);

    public string? UnavailableReason
    {
        get
        {
            if (EngineAvailable) return null;
            var missing = new List<string>();
            if (!File.Exists(YtDlpPath)) missing.Add("yt-dlp.exe");
            if (!File.Exists(FfmpegPath)) missing.Add("ffmpeg.exe");
            return $"Falta(n) {string.Join(" y ", missing)} en la carpeta tools del proyecto " +
                   $"({Path.GetFullPath(_settings.ToolsPath)}). Ver README, sección Novedades v1.2.";
        }
    }

    public async Task<DownloadResult> DownloadAsync(
        string url, string targetFolder, IProgress<double> progress, CancellationToken ct)
    {
        // -f: mejor video+audio hasta el tope de calidad, en mp4 si se puede;
        // --merge-output-format: si video y audio vienen separados, ffmpeg los une;
        // --max-filesize: tope del PRD 4.5; --newline: cada avance en línea nueva
        // (sin esto yt-dlp sobreescribe la misma línea y no se puede parsear);
        // --no-playlist: si el link apunta a una lista, solo el video puntual.
        var arguments =
            $"--newline --no-playlist --no-warnings " +
            $"--ffmpeg-location \"{Path.GetFullPath(_settings.ToolsPath)}\" " +
            $"-f \"bv*[height<={_settings.MaxQuality}]+ba/b[height<={_settings.MaxQuality}]/b\" " +
            $"--merge-output-format mp4 " +
            $"--max-filesize {_settings.MaxSizeMB}m " +
            $"--socket-timeout 30 " +
            $"-o \"{Path.Combine(targetFolder, "%(title).80s [%(id)s].%(ext)s")}\" " +
            $"\"{url}\"";

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Path.GetFullPath(YtDlpPath),
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            }
        };

        var output = new StringBuilder();
        var errors = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            output.AppendLine(e.Data);
            var m = ProgressRegex().Match(e.Data);
            if (m.Success && double.TryParse(m.Groups[1].Value,
                System.Globalization.CultureInfo.InvariantCulture, out var pct))
            {
                progress.Report(pct);
            }
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null) errors.AppendLine(e.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        // Cancelación (usuario o watchdog): matar el proceso y su árbol
        await using var registration = ct.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
        });

        await process.WaitForExitAsync(CancellationToken.None);
        ct.ThrowIfCancellationRequested(); // si se canceló, propagar como cancelación

        var outputText = output.ToString();
        var errorText = errors.ToString();

        if (process.ExitCode == 0)
        {
            // Caso especial: --max-filesize hace que yt-dlp OMITA la descarga
            // pero salga con código 0 — hay que detectarlo por el texto.
            if (outputText.Contains("max-filesize", StringComparison.OrdinalIgnoreCase) ||
                outputText.Contains("File is larger than", StringComparison.OrdinalIgnoreCase))
                return DownloadResult.Error(DownloadErrorType.SizeExceeded);

            // El archivo final: el más reciente de la carpeta que no sea parcial
            var file = new DirectoryInfo(targetFolder)
                .GetFiles()
                .Where(f => !f.Name.EndsWith(".part") && !f.Name.EndsWith(".ytdl"))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();

            return file is null
                ? DownloadResult.Error(DownloadErrorType.Unknown, "yt-dlp terminó sin producir archivo")
                : DownloadResult.Ok(file.FullName);
        }

        return DownloadResult.Error(ClassifyError(errorText + outputText), Truncate(errorText));
    }

    /// <summary>Mapeo de los textos de error de yt-dlp a tipos (tabla del PRD 6.2).</summary>
    private static DownloadErrorType ClassifyError(string text)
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

    private static string? Truncate(string text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim() is { Length: > 300 } t ? t[..300] : text.Trim();
}
