using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.DTOs.Categories;
using MediaOrganizer.Application.Validators;
using MediaOrganizer.Domain.Enums;

namespace MediaOrganizer.Tests;

/// <summary>
/// Tipos de archivo soportados (PRD 5.1/5.2) y nombres de categoría, que se
/// convierten en carpetas físicas en el disco del usuario.
/// </summary>
public class FilesAndCategoriesTests
{
    [Theory]
    [InlineData("video.MP4", ItemType.Video)]
    [InlineData("clip.webm", ItemType.Video)]
    [InlineData("foto.jpeg", ItemType.Image)]
    [InlineData("documento.pdf", ItemType.File)]
    [InlineData("sin-extension", ItemType.File)]
    public void Resuelve_el_tipo_por_extension(string fileName, ItemType expected) =>
        Assert.Equal(expected, SupportedFormats.ResolveType(fileName));

    [Fact]
    public void Un_archivo_generico_se_clasifica_pero_no_se_previsualiza() =>
        Assert.False(SupportedFormats.IsPreviewable(ItemType.File));

    [Theory]
    [InlineData("Cocina")]
    [InlineData("Recetas v1.2")]
    [InlineData("Música y baile")]
    public void Nombres_de_categoria_validos(string name) =>
        Assert.True(new CreateCategoryValidator().Validate(new CreateCategoryRequest(name)).IsValid);

    [Theory]
    [InlineData("..")]            // carpeta padre de Organizado (path traversal)
    [InlineData(".")]
    [InlineData(@"..\Windows")]   // separador de ruta
    [InlineData("a/b")]
    [InlineData("Cocina.")]       // Windows recorta el punto final
    [InlineData("Cocina ")]       // y el espacio final
    [InlineData("")]
    public void Nombres_de_categoria_que_no_son_una_carpeta_hija_segura(string name)
    {
        Assert.False(new CreateCategoryValidator().Validate(new CreateCategoryRequest(name)).IsValid);
        Assert.False(new UpdateCategoryValidator().Validate(new UpdateCategoryRequest(name)).IsValid);
    }
}
