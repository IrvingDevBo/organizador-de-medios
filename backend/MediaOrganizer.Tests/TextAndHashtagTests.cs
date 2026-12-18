using MediaOrganizer.Application.Common;
using MediaOrganizer.Domain.Common;

namespace MediaOrganizer.Tests;

/// <summary>Búsqueda sin acentos (RF-B02) y hashtags como etiquetas (RF-F01/F05).</summary>
public class TextAndHashtagTests
{
    [Theory]
    [InlineData("Salteñas Rápidas", "saltenas rapidas")]
    [InlineData("ÜBER Ñandú", "uber nandu")]
    [InlineData(null, "")]
    [InlineData("  ", "")]
    public void TextNormalizer_quita_acentos_y_pasa_a_minusculas(string? input, string expected) =>
        Assert.Equal(expected, TextNormalizer.Normalize(input));

    [Fact]
    public void Hashtags_se_deduplican_por_forma_normalizada_y_conservan_el_primer_display()
    {
        var tags = HashtagExtractor.Extract("Receta #Receta para hoy #rápido #receta #RAPIDO");

        Assert.Equal(
            [("receta", "Receta"), ("rapido", "rápido")],
            tags);
    }

    [Fact]
    public void El_hashtag_termina_en_el_primer_signo()
    {
        var tags = HashtagExtractor.Extract("#pollo-frito y #cena_rapida!");

        Assert.Equal(["pollo", "cena_rapida"], tags.Select(t => t.Name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("sin etiquetas aquí")]
    [InlineData("# suelto")]
    public void Sin_hashtags_devuelve_lista_vacia(string? text) =>
        Assert.Empty(HashtagExtractor.Extract(text));
}
