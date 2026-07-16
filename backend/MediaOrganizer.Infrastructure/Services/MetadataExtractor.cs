using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// v1.3 — Implementación de IMetadataExtractor (PRD "Fecha de publicación").
/// Dos vías, en orden (sección 4 del PRD):
///  1) yt-dlp --dump-single-json --skip-download: consulta los metadatos SIN
///     descargar el video; el JSON trae upload_date/timestamp. Reutiliza el
///     mismo yt-dlp.exe de la descarga (tools/).
///  2) Open Graph / JSON-LD: para links que no son video, un GET al HTML y se
///     leen las meta-tags de fecha. Sin librería nueva (HttpClient + regex).
/// El resultado se tipifica (Fetched/WithoutDate/Failed) para no reintentar a
/// ciegas los que definitivamente no tienen fecha (RF-FP07).
/// </summary>
public partial class MetadataExtractor : IMetadataExtractor
{
    private readonly DownloadSettings _settings;

    // HttpClient estático y reutilizado: crear uno por request agota los
    // sockets del sistema (patrón recomendado por .NET). El User-Agent evita
    // que algunos sitios rechacen la petición.
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) OrganizadorMedios/1.3");
        return http;
    }

    [GeneratedRegex(@"<meta[^>]+property=[""']article:published_time[""'][^>]+content=[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgDateRegex();

    [GeneratedRegex(@"<meta[^>]+content=[""']([^""']+)[""'][^>]+property=[""']article:published_time[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgDateReversedRegex();

    [GeneratedRegex(@"""datePublished""\s*:\s*""([^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex JsonLdDateRegex();

    public MetadataExtractor(IOptions<DownloadSettings> settings)
    {
        _settings = settings.Value;
    }

    private string YtDlpPath => Path.Combine(_settings.ToolsPath, "yt-dlp.exe");

    public async Task<MetadataResult> GetDateAsync(string url, CancellationToken ct)
    {
        var hadTransientFailure = false;

        // ── Vía 1: yt-dlp metadatos ──
        if (File.Exists(YtDlpPath))
        {
            var (date, failed) = await TryYtDlpAsync(url, ct);
            if (date is not null) return MetadataResult.Ok(date.Value, "yt-dlp");
            hadTransientFailure |= failed;
        }

        // ── Vía 2: Open Graph / JSON-LD ──
        {
            var (date, failed) = await TryOpenGraphAsync(url, ct);
            if (date is not null) return MetadataResult.Ok(date.Value, "opengraph");
            hadTransientFailure |= failed;
        }

        // Si ninguna vía dio fecha: distinguir "no hay" de "falló la red"
        return hadTransientFailure ? MetadataResult.Failed : MetadataResult.WithoutDate;
    }

    /// <summary>Devuelve (fecha, hubo fallo transitorio). Fecha null = no encontrada.</summary>
    private async Task<(DateTime? Date, bool Failed)> TryYtDlpAsync(string url, CancellationToken ct)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = Path.GetFullPath(YtDlpPath),
                    Arguments = $"--dump-single-json --skip-download --no-warnings --no-playlist \"{url}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                }
            };

            process.Start();

            // Al cancelar (o timeout), matar el proceso y su árbol para no
            // dejar un yt-dlp huérfano — igual que en el descargador.
            await using var registration = ct.Register(() =>
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
            });

            var jsonTask = process.StandardOutput.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);
            var json = await jsonTask;

            // ExitCode != 0 suele ser "no es un video / URL no soportada":
            // no es un fallo transitorio, es "esta vía no aplica".
            if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(json))
                return (null, false);

            return (ParseYtDlpDate(json), false);
        }
        catch (OperationCanceledException)
        {
            return (null, true); // timeout/cancelación → reintentable
        }
        catch
        {
            return (null, false); // error al lanzar el process: seguimos con OG
        }
    }

    /// <summary>Lee upload_date, timestamp o release_timestamp del JSON de yt-dlp.</summary>
    private static DateTime? ParseYtDlpDate(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // upload_date: "AAAAMMDD"
            if (root.TryGetProperty("upload_date", out var up) && up.ValueKind == JsonValueKind.String &&
                DateTime.TryParseExact(up.GetString(), "yyyyMMdd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var uploadDate))
                return uploadDate;

            // timestamp / release_timestamp: unix (segundos)
            foreach (var field in new[] { "timestamp", "release_timestamp" })
            {
                if (root.TryGetProperty(field, out var ts) && ts.ValueKind == JsonValueKind.Number &&
                    ts.TryGetInt64(out var unix))
                    return DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime;
            }
        }
        catch (JsonException) { /* JSON inesperado → sin date por esta vía */ }
        return null;
    }

    private async Task<(DateTime? Date, bool Failed)> TryOpenGraphAsync(string url, CancellationToken ct)
    {
        try
        {
            using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode) return (null, false);

            var contentType = resp.Content.Headers.ContentType?.MediaType ?? "";
            if (!contentType.Contains("html", StringComparison.OrdinalIgnoreCase)) return (null, false);

            var html = await resp.Content.ReadAsStringAsync(ct);

            var m = OgDateRegex().Match(html);
            if (!m.Success) m = OgDateReversedRegex().Match(html);
            if (!m.Success) m = JsonLdDateRegex().Match(html);

            if (m.Success && DateTime.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var date))
                return (date, false);

            return (null, false);
        }
        catch (OperationCanceledException)
        {
            return (null, true); // timeout → reintentable
        }
        catch (HttpRequestException)
        {
            return (null, true); // red caída → reintentable
        }
        catch
        {
            return (null, false);
        }
    }
}
