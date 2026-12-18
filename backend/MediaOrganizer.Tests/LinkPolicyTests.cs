using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Interfaces;

namespace MediaOrganizer.Tests;

/// <summary>
/// Política de descarga y previsualización de links (v1.2 y v1.11): cómo se
/// leen los errores de yt-dlp y qué badge de disponibilidad ve el usuario.
/// </summary>
public class LinkPolicyTests
{
    [Theory]
    [InlineData("ERROR: Unsupported URL: https://example.com", DownloadErrorType.NotAVideo)]
    [InlineData("ERROR: [youtube] abc: Private video. Sign in if you've been granted access", DownloadErrorType.PrivateOrDeleted)]
    [InlineData("ERROR: Sign in to confirm your age", DownloadErrorType.LoginRequired)]
    [InlineData("ERROR: This video is DRM protected", DownloadErrorType.NotAllowed)]
    [InlineData("ERROR: Read timed out", DownloadErrorType.Network)]
    [InlineData("algo que nadie esperaba", DownloadErrorType.Unknown)]
    public void Clasifica_los_errores_de_yt_dlp(string stderr, DownloadErrorType expected) =>
        Assert.Equal(expected, YtDlpErrorClassifier.Classify(stderr));

    [Theory]
    [InlineData(200, LinkAvailability.Available)]
    [InlineData(404, LinkAvailability.Unavailable)]
    [InlineData(410, LinkAvailability.Unavailable)]
    [InlineData(403, LinkAvailability.LoginRequired)]
    [InlineData(500, LinkAvailability.Unknown)]
    [InlineData(429, LinkAvailability.Unknown)]
    public void Codigo_HTTP_a_disponibilidad(int status, LinkAvailability expected) =>
        Assert.Equal(expected, LinkPreviewMapper.FromHttpStatus(status).Availability);

    [Fact]
    public void Solo_privado_o_eliminado_marca_el_link_como_muerto()
    {
        Assert.Equal(LinkAvailability.Unavailable,
            LinkPreviewMapper.FromYtDlpError(DownloadErrorType.PrivateOrDeleted).Availability);

        // Con DRM no se puede descargar, pero el link abre: no se afirma que esté muerto.
        Assert.Equal(LinkAvailability.Unknown,
            LinkPreviewMapper.FromYtDlpError(DownloadErrorType.NotAllowed).Availability);
    }

    [Theory]
    [InlineData("Inicia sesión o regístrate para verlo", true)]
    [InlineData("Facebook - log in or sign up", true)]
    [InlineData("Receta de salteñas caseras", false)]
    [InlineData(null, false)]
    public void Detecta_muros_de_login_por_titulo(string? title, bool expected) =>
        Assert.Equal(expected, LinkPreviewMapper.LooksLikeLoginWall(title));

    [Fact]
    public void Un_articulo_largo_sobre_iniciar_sesion_no_es_un_muro_de_login() =>
        Assert.False(LinkPreviewMapper.LooksLikeLoginWall(
            "Cómo iniciar sesión sin contraseñas en 2026: guía completa con passkeys, " +
            "autenticación en dos pasos y todo lo que necesitas saber para empezar hoy"));

    [Fact]
    public void Disponibilidad_al_contrato_HTTP() =>
        Assert.Equal("login_required", LinkPreviewMapper.ToContract(LinkAvailability.LoginRequired));
}
