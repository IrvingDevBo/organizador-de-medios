using MediaOrganizer.Application.Interfaces;

namespace MediaOrganizer.Application.Common;

/// <summary>
/// v1.11 — Disponibilidad de un link, tal como la ve el usuario en el badge.
/// NO se persiste (decisión v1.11: los metadatos de preview solo viven en
/// memoria) ni se guarda en la BD, así que no es un enum de Domain: es
/// vocabulario del contrato HTTP, y por eso vive junto a su mapeo.
/// </summary>
public enum LinkAvailability
{
    Available,      // ✅ el contenido responde
    Unavailable,    // ⛔ privado, eliminado o inexistente
    LoginRequired,  // ⛔ existe, pero pide sesión (Facebook/Instagram sin login)
    Unknown         // ❓ no se pudo determinar (red, timeout, error raro)
}

/// <summary>
/// v1.11 — POLÍTICA PURA de la previsualización (§3.1 de la metodología, y lo
/// que pide el PRD en "Consideraciones técnicas": el mapeo va en una función
/// pura testeable, no enterrado en el servicio que habla con la red).
///
/// QUÉ: decide, a partir de un fallo ya clasificado de yt-dlp o de un código
/// HTTP, qué badge ve el usuario. Sin I/O: entra un enum o un int, sale un
/// veredicto. Se puede probar sin red ni yt-dlp.
///
/// POR QUÉ importa el matiz: la pregunta del usuario al revisar el inbox no
/// es "¿puedo descargar esto?" sino "¿este link sigue vivo?". Son distintas.
/// Un video con DRM (NotAllowed) NO se puede descargar pero el link abre
/// perfectamente; decir ⛔ ahí sería mentir y el usuario borraría un link
/// bueno. Por eso solo PrivateOrDeleted — el link realmente muerto — gana el
/// ⛔, y todo lo dudoso cae en ❓ (v1.11: ante la duda, no opinar; el usuario
/// abre el link y decide, que es exactamente lo que hacía antes).
/// </summary>
public static class LinkPreviewMapper
{
    // Valores del contrato HTTP (inglés y minúsculas, como todo desde v1.10).
    public const string SourceYtDlp = "ytdlp";
    public const string SourceOpenGraph = "opengraph";
    public const string SourceNone = "none";

    /// <summary>
    /// Veredicto a partir de un error de yt-dlp ya clasificado.
    ///
    /// NotAVideo NO aparece aquí a propósito: no es un fallo de
    /// disponibilidad sino "esta vía no aplica" (un artículo, un post de
    /// texto). El llamador lo trata cayendo a Open Graph, que es quien sabrá
    /// si la página existe. Si igual llegara aquí, ❓ es la respuesta honesta.
    /// </summary>
    public static (LinkAvailability Availability, DownloadErrorType? Reason) FromYtDlpError(
        DownloadErrorType error) => error switch
    {
        // El único caso en que afirmamos que el link está muerto.
        DownloadErrorType.PrivateOrDeleted => (LinkAvailability.Unavailable, error),

        // Existe, pero detrás de una sesión. Esperado en Facebook/Instagram.
        DownloadErrorType.LoginRequired => (LinkAvailability.LoginRequired, error),

        // Red, DRM, tamaño, raro: el link puede estar perfectamente vivo.
        // Se conserva el motivo para que la UI pueda explicar el ❓.
        _ => (LinkAvailability.Unknown, error)
    };

    /// <summary>
    /// Veredicto a partir del código HTTP del fallback Open Graph.
    /// Aquí SÍ se puede afirmar "muerto": un 404/410 sobre la propia página
    /// es la señal más directa que existe de que el contenido ya no está.
    /// </summary>
    public static (LinkAvailability Availability, DownloadErrorType? Reason) FromHttpStatus(int status)
    {
        if (status is >= 200 and < 300) return (LinkAvailability.Available, null);

        return status switch
        {
            404 or 410 => (LinkAvailability.Unavailable, DownloadErrorType.PrivateOrDeleted),
            401 or 403 => (LinkAvailability.LoginRequired, DownloadErrorType.LoginRequired),
            // 5xx, 429, redirecciones raras: el sitio falla, el link no
            // necesariamente. No opinamos.
            _ => (LinkAvailability.Unknown, DownloadErrorType.Unknown)
        };
    }

    /// <summary>
    /// v1.11 — BUG ENCONTRADO EJECUTANDO (no compilando), con los links
    /// reales del usuario.
    ///
    /// QUÉ pasaba: Facebook responde **HTTP 200** a un contenido que en
    /// realidad exige sesión, y sirve el muro de login como si fuera la
    /// página. El mapeo por código HTTP lo daba por ✅ disponible y la UI
    /// mostraba un badge "✅ Disponible" justo encima del título
    /// "Inicia sesión o regístrate para verlo": el badge contradiciéndose a
    /// sí mismo, en el caso MÁS frecuente del inbox de este usuario.
    ///
    /// POR QUÉ el código HTTP no alcanza: 200 significa "te devolví una
    /// página", no "te devolví la página que pediste". Para los sitios que
    /// no usan 401/403 hay que mirar QUÉ página devolvieron.
    ///
    /// Es una HEURÍSTICA, y por eso vive aquí: es política pura, se prueba
    /// sin red, y la lista se amplía cuando aparezca otra plataforma. Se
    /// exige que el título sea CORTO además de contener la frase: los muros
    /// de login tienen títulos escuetos, mientras que un artículo legítimo
    /// sobre autenticación ("Cómo iniciar sesión sin contraseñas en 2026 —
    /// guía completa") es largo y no debe marcarse.
    /// </summary>
    public static bool LooksLikeLoginWall(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return false;

        // Un muro de login se presenta con un título breve. Por encima de
        // esto, es contenido de verdad que habla de sesiones.
        if (title.Length > 120) return false;

        return LoginWallPhrases.Any(p => title.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Frases observadas en los muros de login. En español e inglés porque
    /// la plataforma responde en el idioma que deduce del pedido, no en el
    /// del usuario.
    /// </summary>
    private static readonly string[] LoginWallPhrases =
    [
        "inicia sesión", "iniciar sesión", "regístrate para",  // Facebook/Instagram ES
        "log in or sign up", "log into facebook", "login • instagram",
        "see posts, photos and more"                            // Facebook EN
    ];

    /// <summary>Enum → valor del contrato: Available → "available", LoginRequired → "login_required".</summary>
    public static string ToContract(LinkAvailability availability) => availability switch
    {
        LinkAvailability.Available => "available",
        LinkAvailability.Unavailable => "unavailable",
        LinkAvailability.LoginRequired => "login_required",
        _ => "unknown"
    };
}
