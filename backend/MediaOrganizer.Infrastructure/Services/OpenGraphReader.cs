using System.Net;
using System.Text.RegularExpressions;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// v1.11 — Lector de Open Graph / JSON-LD: un GET al HTML de una URL y las
/// meta-tags que traiga.
///
/// QUÉ cambió en v1.11: este mecanismo existía desde v1.3 pero vivía DENTRO
/// de MetadataExtractor, que solo sabía sacar la fecha. La preview de links
/// necesita del mismo HTML el título y la miniatura. Las opciones eran
/// copiar el HttpClient + las regex en un segundo servicio (dos copias que
/// divergen a la primera plataforma rara) o extraer el lector una vez y que
/// lo usen los dos. Es lo segundo: MetadataExtractor sigue pidiendo la fecha,
/// LinkPreviewFetcher pide título y miniatura, y el GET se escribe una vez.
///
/// El PRD v1.11 pide explícitamente NO reconstruir la infraestructura
/// existente; esto es lo que significa en la práctica.
///
/// Sin librería nueva: HttpClient + regex, igual que en v1.3. Un parser de
/// HTML de verdad (AngleSharp) sería mejor si hiciera falta navegar el DOM,
/// pero para cuatro meta-tags no justifica una dependencia.
/// </summary>
public partial class OpenGraphReader
{
    // CONCEPTO: HttpClient estático y reutilizado. Crear uno por petición
    // agota los sockets del sistema (cada instancia abre su propio pool y no
    // lo suelta al liberarse) — patrón recomendado por .NET. El User-Agent
    // evita que algunos sitios rechacen la petición por parecer un bot.
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) OrganizadorMedios/1.11");
        return http;
    }

    // Las meta-tags se escriben en los dos órdenes posibles (property antes o
    // después de content), así que cada una lleva su variante invertida.
    [GeneratedRegex(@"<meta[^>]+property=[""']article:published_time[""'][^>]+content=[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgDateRegex();

    [GeneratedRegex(@"<meta[^>]+content=[""']([^""']+)[""'][^>]+property=[""']article:published_time[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgDateReversedRegex();

    [GeneratedRegex(@"""datePublished""\s*:\s*""([^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex JsonLdDateRegex();

    // v1.11 — title/image/site_name para la preview. "property" es el estándar
    // de Open Graph, pero muchos sitios usan "name": se aceptan ambos.
    [GeneratedRegex(@"<meta[^>]+(?:property|name)=[""']og:title[""'][^>]+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgTitleRegex();

    [GeneratedRegex(@"<meta[^>]+content=[""']([^""']*)[""'][^>]+(?:property|name)=[""']og:title[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgTitleReversedRegex();

    [GeneratedRegex(@"<meta[^>]+(?:property|name)=[""']og:image(?::url)?[""'][^>]+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgImageRegex();

    [GeneratedRegex(@"<meta[^>]+content=[""']([^""']*)[""'][^>]+(?:property|name)=[""']og:image(?::url)?[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgImageReversedRegex();

    [GeneratedRegex(@"<meta[^>]+(?:property|name)=[""']og:site_name[""'][^>]+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgSiteNameRegex();

    // Último recurso para el título: el <title> de la página.
    [GeneratedRegex(@"<title[^>]*>([^<]{1,300})</title>", RegexOptions.IgnoreCase)]
    private static partial Regex HtmlTitleRegex();

    /// <summary>
    /// Pide el HTML y devuelve lo que encuentre. NUNCA lanza: los fallos
    /// vuelven tipificados en el resultado (misma regla que el resto de los
    /// puertos hacia afuera).
    /// </summary>
    public async Task<OpenGraphResult> ReadAsync(string url, CancellationToken ct)
    {
        try
        {
            // ResponseHeadersRead: no se descarga el cuerpo hasta saber que es
            // HTML — si el link apunta a un .zip de 2 GB, no lo bajamos.
            using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            var status = (int)resp.StatusCode;

            if (!resp.IsSuccessStatusCode) return OpenGraphResult.Responded(status);

            var contentType = resp.Content.Headers.ContentType?.MediaType ?? "";
            if (!contentType.Contains("html", StringComparison.OrdinalIgnoreCase))
                return OpenGraphResult.Responded(status); // responde, pero no hay tags que leer

            var html = await resp.Content.ReadAsStringAsync(ct);

            return new OpenGraphResult(
                status,
                Title: Clean(FirstMatch(html, OgTitleRegex(), OgTitleReversedRegex(), HtmlTitleRegex())),
                ImageUrl: Absolutize(Clean(FirstMatch(html, OgImageRegex(), OgImageReversedRegex())), url),
                PublishedDateRaw: FirstMatch(html, OgDateRegex(), OgDateReversedRegex(), JsonLdDateRegex()),
                SiteName: Clean(FirstMatch(html, OgSiteNameRegex())),
                TransientFailure: false);
        }
        catch (OperationCanceledException)
        {
            return OpenGraphResult.Failed; // timeout/cancelación → reintentable
        }
        catch (HttpRequestException)
        {
            return OpenGraphResult.Failed; // red caída → reintentable
        }
        catch
        {
            // URL malformada, redirección infinita, TLS roto…: no es
            // transitorio, no tiene sentido reintentar.
            return OpenGraphResult.Unreachable;
        }
    }

    private static string? FirstMatch(string html, params Regex[] regexes)
    {
        foreach (var regex in regexes)
        {
            var m = regex.Match(html);
            if (m.Success && !string.IsNullOrWhiteSpace(m.Groups[1].Value)) return m.Groups[1].Value;
        }
        return null;
    }

    /// <summary>Las meta-tags vienen con entidades HTML (&amp;amp;, &amp;#39;): se decodifican.</summary>
    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : WebUtility.HtmlDecode(value).Trim();

    /// <summary>
    /// og:image puede venir relativa ("/img/portada.jpg"). El &lt;img&gt; del
    /// navegador la resolvería contra localhost:5173 y no cargaría nada, así
    /// que se resuelve aquí contra la URL de la página.
    /// </summary>
    private static string? Absolutize(string? imageUrl, string pageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl)) return null;
        if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var abs)) return abs.ToString();
        return Uri.TryCreate(new Uri(pageUrl), imageUrl, out var resolved) ? resolved.ToString() : null;
    }
}

/// <summary>
/// Lo que devolvió el sitio. Se distingue "respondió algo" de "no hubo
/// respuesta" porque significan cosas opuestas para el badge: un 404 dice que
/// el link está muerto; la red caída no dice nada del link.
/// </summary>
/// <param name="StatusCode">Código HTTP, o null si no hubo respuesta.</param>
/// <param name="TransientFailure">true = falló la red/timeout → reintentable.</param>
public record OpenGraphResult(
    int? StatusCode,
    string? Title,
    string? ImageUrl,
    string? PublishedDateRaw,
    string? SiteName,
    bool TransientFailure)
{
    /// <summary>El sitio respondió, pero sin tags aprovechables.</summary>
    public static OpenGraphResult Responded(int status) => new(status, null, null, null, null, false);

    /// <summary>No hubo respuesta por un fallo transitorio (red, timeout).</summary>
    public static readonly OpenGraphResult Failed = new(null, null, null, null, null, true);

    /// <summary>No hubo respuesta y no tiene sentido reintentar (URL rota).</summary>
    public static readonly OpenGraphResult Unreachable = new(null, null, null, null, null, false);
}
