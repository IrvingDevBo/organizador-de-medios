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
    private readonly DescargaSettings _settings;

    [GeneratedRegex(@"\[download\]\s+([\d.]+)%")]
    private static partial Regex RegexProgreso();

    public YtDlpDownloader(IOptions<DescargaSettings> settings)
    {
        _settings = settings.Value;
    }

    private string RutaYtDlp => Path.Combine(_settings.RutaHerramientas, "yt-dlp.exe");
    private string RutaFfmpeg => Path.Combine(_settings.RutaHerramientas, "ffmpeg.exe");

    public bool MotorDisponible => File.Exists(RutaYtDlp) && File.Exists(RutaFfmpeg);

    public string? MotivoNoDisponible
    {
        get
        {
            if (MotorDisponible) return null;
            var faltan = new List<string>();
            if (!File.Exists(RutaYtDlp)) faltan.Add("yt-dlp.exe");
            if (!File.Exists(RutaFfmpeg)) faltan.Add("ffmpeg.exe");
            return $"Falta(n) {string.Join(" y ", faltan)} en la carpeta tools del proyecto " +
                   $"({Path.GetFullPath(_settings.RutaHerramientas)}). Ver README, sección Novedades v1.2.";
        }
    }

    public async Task<ResultadoDescarga> DescargarAsync(
        string url, string carpetaDestino, IProgress<double> progreso, CancellationToken ct)
    {
        // -f: mejor video+audio hasta el tope de calidad, en mp4 si se puede;
        // --merge-output-format: si video y audio vienen separados, ffmpeg los une;
        // --max-filesize: tope del PRD 4.5; --newline: cada avance en línea nueva
        // (sin esto yt-dlp sobreescribe la misma línea y no se puede parsear);
        // --no-playlist: si el link apunta a una lista, solo el video puntual.
        var argumentos =
            $"--newline --no-playlist --no-warnings " +
            $"--ffmpeg-location \"{Path.GetFullPath(_settings.RutaHerramientas)}\" " +
            $"-f \"bv*[height<={_settings.CalidadMaxima}]+ba/b[height<={_settings.CalidadMaxima}]/b\" " +
            $"--merge-output-format mp4 " +
            $"--max-filesize {_settings.TamanoMaxMB}m " +
            $"--socket-timeout 30 " +
            $"-o \"{Path.Combine(carpetaDestino, "%(title).80s [%(id)s].%(ext)s")}\" " +
            $"\"{url}\"";

        using var proceso = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Path.GetFullPath(RutaYtDlp),
                Arguments = argumentos,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            }
        };

        var salida = new StringBuilder();
        var errores = new StringBuilder();

        proceso.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            salida.AppendLine(e.Data);
            var m = RegexProgreso().Match(e.Data);
            if (m.Success && double.TryParse(m.Groups[1].Value,
                System.Globalization.CultureInfo.InvariantCulture, out var pct))
            {
                progreso.Report(pct);
            }
        };
        proceso.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null) errores.AppendLine(e.Data);
        };

        proceso.Start();
        proceso.BeginOutputReadLine();
        proceso.BeginErrorReadLine();

        // Cancelación (usuario o watchdog): matar el proceso y su árbol
        await using var registro = ct.Register(() =>
        {
            try { if (!proceso.HasExited) proceso.Kill(entireProcessTree: true); } catch { }
        });

        await proceso.WaitForExitAsync(CancellationToken.None);
        ct.ThrowIfCancellationRequested(); // si se canceló, propagar como cancelación

        var textoSalida = salida.ToString();
        var textoError = errores.ToString();

        if (proceso.ExitCode == 0)
        {
            // Caso especial: --max-filesize hace que yt-dlp OMITA la descarga
            // pero salga con código 0 — hay que detectarlo por el texto.
            if (textoSalida.Contains("max-filesize", StringComparison.OrdinalIgnoreCase) ||
                textoSalida.Contains("File is larger than", StringComparison.OrdinalIgnoreCase))
                return ResultadoDescarga.Error(TipoErrorDescarga.TamanoExcedido);

            // El archivo final: el más reciente de la carpeta que no sea parcial
            var archivo = new DirectoryInfo(carpetaDestino)
                .GetFiles()
                .Where(f => !f.Name.EndsWith(".part") && !f.Name.EndsWith(".ytdl"))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();

            return archivo is null
                ? ResultadoDescarga.Error(TipoErrorDescarga.Desconocido, "yt-dlp terminó sin producir archivo")
                : ResultadoDescarga.Ok(archivo.FullName);
        }

        return ResultadoDescarga.Error(ClasificarError(textoError + textoSalida), Recortar(textoError));
    }

    /// <summary>Mapeo de los textos de error de yt-dlp a tipos (tabla del PRD 6.2).</summary>
    private static TipoErrorDescarga ClasificarError(string texto)
    {
        bool Contiene(params string[] patrones) =>
            patrones.Any(p => texto.Contains(p, StringComparison.OrdinalIgnoreCase));

        if (Contiene("Unsupported URL", "No video formats", "no video", "Unable to extract",
                     "is not a valid URL")) return TipoErrorDescarga.NoEsVideo;
        if (Contiene("Private video", "unavailable", "has been removed", "does not exist",
                     "This post", "account has been terminated")) return TipoErrorDescarga.PrivadoOEliminado;
        if (Contiene("login", "sign in", "cookies", "age-restricted", "age restricted",
                     "authentication")) return TipoErrorDescarga.RequiereLogin;
        if (Contiene("DRM")) return TipoErrorDescarga.NoPermitido;
        if (Contiene("timed out", "getaddrinfo", "Temporary failure", "Connection",
                     "network", "unable to download")) return TipoErrorDescarga.Red;
        return TipoErrorDescarga.Desconocido;
    }

    private static string? Recortar(string texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim() is { Length: > 300 } t ? t[..300] : texto.Trim();
}
