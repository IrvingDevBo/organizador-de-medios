using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.DTOs.Categorias;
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
        item.Tipo.ToString().ToLowerInvariant(),
        item.Nombre,
        item.RutaActual,
        item.Url,
        item.CategoriaId,
        item.Categoria?.Nombre,
        item.Estrellas,
        item.Estado.ToString().ToLowerInvariant(),
        item.FechaIngreso,
        item.FechaClasificacion,
        FormatosSoportados.EsPrevisualizable(item.Tipo),
        item.Tipo == TipoItem.Link ? null : Path.GetExtension(item.Nombre).ToLowerInvariant(),
        // v1.1: descripción, etiquetas (si la navegación está cargada) y URL de origen
        item.Descripcion,
        item.ItemEtiquetas.Select(ie => ie.Etiqueta.Display).OrderBy(d => d).ToList(),
        item.UrlOrigen,
        // v1.3: fecha de publicación
        item.FechaPublicacion,
        item.FechaPublicacionConsultada);

    public static CategoriaDto ToDto(this Categoria categoria, int cantidadItems) =>
        new(categoria.Id, categoria.Nombre, categoria.Carpeta, cantidadItems, categoria.Icono);
}
