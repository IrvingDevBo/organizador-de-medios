namespace MediaOrganizer.Domain.Common;

/// <summary>
/// v1.2 — PRD "Links duplicados", sección 4: dos links son duplicados si
/// sus URLs NORMALIZADAS son idénticas. Reglas, en orden:
///  1. Esquema y dominio en minúsculas.
///  2. Sin barra final.
///  3. Sin parámetros de tracking (utm_*, fbclid, etc.) — los que
///     identifican contenido (ej. ?v= de YouTube) se conservan.
///  4. Equivalencias triviales: youtu.be/X = youtube.com/watch?v=X;
///     www. y m. son el mismo host.
/// Los acortadores (bit.ly...) NO se resuelven en v1: requeriría red.
/// </summary>
public static class UrlNormalizador
{
    // Parámetros de tracking conocidos (RF-DUP09: lista mantenible).
    // Comparación exacta salvo "utm_" que es por prefijo.
    private static readonly HashSet<string> ParametrosTracking = new(StringComparer.OrdinalIgnoreCase)
    {
        "fbclid", "gclid", "igsh", "igshid", "si", "feature", "ref", "ref_src",
        "mibextid", "rdid", "share_id", "s", "t", "mc_cid", "mc_eid"
    };

    public static string? Normalizar(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            // No es una URL http(s) válida: se usa tal cual en minúsculas,
            // mejor un valor imperfecto que un duplicado invisible.
            return url.Trim().ToLowerInvariant();
        }

        // Regla 1 + 4b: host en minúsculas, sin prefijos www./m. equivalentes
        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host[4..];
        else if (host.StartsWith("m.")) host = host[2..];

        var ruta = uri.AbsolutePath;
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);

        // Regla 4a: youtu.be/XYZ → youtube.com/watch?v=XYZ
        if (host == "youtu.be" && ruta.Length > 1)
        {
            var id = ruta.Trim('/');
            host = "youtube.com";
            ruta = "/watch";
            var soloV = System.Web.HttpUtility.ParseQueryString(string.Empty);
            soloV["v"] = id;
            query = soloV;
        }

        // Regla 3: quitar tracking (utm_* por prefijo + lista exacta)
        var claves = query.AllKeys.Where(k => k is not null).ToList();
        foreach (var clave in claves)
        {
            if (clave!.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) ||
                ParametrosTracking.Contains(clave))
            {
                query.Remove(clave);
            }
        }

        // Regla 2: sin barra final (excepto la raíz "/")
        if (ruta.Length > 1 && ruta.EndsWith('/')) ruta = ruta.TrimEnd('/');

        // Reconstruir: parámetros restantes ordenados alfabéticamente para
        // que "?a=1&b=2" y "?b=2&a=1" den el mismo resultado
        var pares = query.AllKeys
            .Where(k => k is not null)
            .OrderBy(k => k, StringComparer.Ordinal)
            .Select(k => $"{k}={query[k]}")
            .ToList();

        var resultado = $"https://{host}{ruta}";
        if (pares.Count > 0) resultado += "?" + string.Join("&", pares);
        return resultado.ToLowerInvariant();
    }
}
