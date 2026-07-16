using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.DTOs.Categories;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Enums;

namespace MediaOrganizer.Application.Mapping;

/// <summary>
/// CONCEPTO: mapeo Entidad → DTO con MÉTODOS DE EXTENSIÓN (sin AutoMapper).
/// QUÉ: "this MediaItem item" convierte ToDto() en un método que se invoca
/// como si fuera de la propia entidad: item.ToDto().
/// POR QUÉ manual y no AutoMapper: para una app de este tamaño el mapeo
/// explícito es más fácil de leer, depurar y refactorizar (el compilador
/// avisa si falta un campo); AutoMapper agrega "magia" por reflexión que
/// aquí no aporta. Decisión documentada en CONCEPTOS.md.
/// </summary>
public static class MappingExtensions
{
    public static MediaItemDto ToDto(this MediaItem item) => new(
        item.Id,
        item.Type.ToString().ToLowerInvariant(),
        item.Name,
        item.CurrentPath,
        item.Url,
        item.CategoryId,
        item.Category?.Name,
        item.Stars,
        item.Status.ToString().ToLowerInvariant(),
        item.AddedAt,
        item.ClassifiedAt,
        SupportedFormats.IsPreviewable(item.Type),
        item.Type == ItemType.Link ? null : Path.GetExtension(item.Name).ToLowerInvariant(),
        // v1.1: descripción, etiquetas (si la navegación está cargada) y URL de origen
        item.Description,
        item.ItemTags.Select(ie => ie.Tag.Display).OrderBy(d => d).ToList(),
        item.SourceUrl,
        // v1.3: fecha de publicación
        item.PublishedAt,
        item.PublishedAtChecked);

    public static CategoryDto ToDto(this Category categoria, int cantidadItems) =>
        new(categoria.Id, categoria.Name, categoria.Folder, cantidadItems, categoria.Icon);
}
