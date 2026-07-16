using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Mapping;
using MediaOrganizer.Domain.Common;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface ILibraryService
{
    Task<List<MediaItemDto>> SearchAsync(int? categoryId, int? minStars, string? type, string? q);
}

/// <summary>
/// RF-11: vista de biblioteca con filtros por categoría, estrellas mínimas,
/// tipo y búsqueda. El filtrado real ocurre en el repositorio (se traduce a
/// SQL); este servicio adapta los parámetros HTTP a tipos del dominio.
///
/// v1.1 (PRD búsqueda en biblioteca): el parámetro q entiende la sintaxis
/// del PRD 4.2:
///   "salteñas masa"    → ambos términos deben aparecer (AND, RF-B04)
///   "#receta"          → filtro por etiqueta exacta (RF-B03)
///   "#receta horno"    → etiqueta Y texto, combinables entre sí y con los
///                        filtros existentes (RF-B05)
/// Los términos se normalizan (minúsculas, sin acentos) para que "saltenas"
/// encuentre "salteñas" (RF-B02).
/// </summary>
public class LibraryService : ILibraryService
{
    private readonly IUnitOfWork _uow;

    public LibraryService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<List<MediaItemDto>> SearchAsync(
        int? categoryId, int? minStars, string? type, string? q)
    {
        // Los valores llegan en minúsculas desde el DTO (el enum se serializa
        // con ToLowerInvariant), por eso el switch compara así.
        ItemType? typeEnum = type?.ToLowerInvariant() switch
        {
            "video" => ItemType.Video,
            "image" => ItemType.Image,
            "link" => ItemType.Link,
            "file" => ItemType.File,
            _ => null
        };

        // Parseo de la consulta: tokens que empiezan con '#' son etiquetas
        // exactas; el resto, términos de texto. Todo normalizado.
        var terms = new List<string>();
        var tags = new List<string>();
        foreach (var token in (q ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (token.StartsWith('#'))
            {
                var tag = TextNormalizer.Normalize(token.TrimStart('#'));
                if (tag.Length > 0) tags.Add(tag);
            }
            else
            {
                terms.Add(TextNormalizer.Normalize(token));
            }
        }

        var items = await _uow.Items.SearchClassifiedAsync(
            categoryId, minStars, typeEnum, terms, tags);
        return items.Select(i => i.ToDto()).ToList();
    }
}
