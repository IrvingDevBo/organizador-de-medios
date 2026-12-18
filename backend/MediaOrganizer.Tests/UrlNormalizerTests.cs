using MediaOrganizer.Domain.Common;

namespace MediaOrganizer.Tests;

/// <summary>
/// Reglas de deduplicación de links (PRD "Links duplicados", sección 4):
/// dos links son el mismo si sus URLs normalizadas son idénticas.
/// </summary>
public class UrlNormalizerTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Vacio_devuelve_null(string? url) =>
        Assert.Null(UrlNormalizer.Normalize(url));

    [Fact]
    public void Quita_parametros_de_tracking_y_conserva_los_de_contenido() =>
        Assert.Equal(
            "https://youtube.com/watch?v=abc",
            UrlNormalizer.Normalize("https://www.youtube.com/watch?v=abc&utm_source=whatsapp&fbclid=xyz&si=123"));

    [Theory]
    [InlineData("https://youtu.be/abc123?si=share", "https://www.youtube.com/watch?v=abc123")]
    [InlineData("https://m.facebook.com/video/1", "https://facebook.com/video/1")]
    [InlineData("http://site.com/x/", "https://SITE.com/x")]
    [InlineData("https://site.com/p?b=2&a=1", "https://site.com/p?a=1&b=2")]
    public void Variantes_triviales_de_la_misma_URL_son_duplicados(string a, string b) =>
        Assert.Equal(UrlNormalizer.Normalize(a), UrlNormalizer.Normalize(b));

    [Fact]
    public void Links_distintos_no_se_confunden() =>
        Assert.NotEqual(
            UrlNormalizer.Normalize("https://youtube.com/watch?v=uno"),
            UrlNormalizer.Normalize("https://youtube.com/watch?v=dos"));

    [Fact]
    public void Texto_que_no_es_URL_se_usa_tal_cual_en_minusculas() =>
        Assert.Equal("no es una url", UrlNormalizer.Normalize("  No Es Una URL "));
}
