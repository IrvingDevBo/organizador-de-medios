using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Mapping;
using MediaOrganizer.Domain.Common;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface IBibliotecaService
{
    Task<List<MediaItemDto>> BuscarAsync(int? categoriaId, int? estrellasMin, string? tipo, string? q);
}

/// <summary>
/// RF-11: vista de biblioteca con filtros por categoría, estrellas mínimas,
/// tipo y búsqueda. El filtrado real ocurre en el repositorio (se traduce a
/// SQL); este servicio adapta los parámetros HTTP a tipos del dominio.
///
/// v1.1 (PRD búsqueda en biblioteca): el parámetro q ahora entiende la
/// sintaxis del PRD 4.2:
///   "salteñas masa"    → ambos términos deben aparecer (AND, RF-B04)
///   "#receta"          → filtro por etiqueta exacta (RF-B03)
///   "#receta horno"    → etiqueta Y texto, combinables entre sí y con los
///                        filtros existentes (RF-B05)
/// Los términos se normalizan (minúsculas, sin acentos) para que "saltenas"
/// encuentre "salteñas" (RF-B02).
/// </summary>
public class BibliotecaService : IBibliotecaService
{
    private readonly IUnitOfWork _uow;

    public BibliotecaService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<List<MediaItemDto>> BuscarAsync(
        int? categoriaId, int? estrellasMin, string? tipo, string? q)
    {
        TipoItem? tipoEnum = tipo?.ToLowerInvariant() switch
        {
            "video" => TipoItem.Video,
            "imagen" => TipoItem.Imagen,
            "link" => TipoItem.Link,
            "archivo" => TipoItem.Archivo,
            _ => null
        };

        // Parseo de la consulta: tokens que empiezan con '#' son etiquetas
        // exactas; el resto, términos de texto. Todo normalizado.
        var terminos = new List<string>();
        var etiquetas = new List<string>();
        foreach (var token in (q ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (token.StartsWith('#'))
            {
                var tag = TextoNormalizador.Normalizar(token.TrimStart('#'));
                if (tag.Length > 0) etiquetas.Add(tag);
            }
            else
            {
                terminos.Add(TextoNormalizador.Normalizar(token));
            }
        }

        var items = await _uow.Items.BuscarClasificadosAsync(
            categoriaId, estrellasMin, tipoEnum, terminos, etiquetas);
        return items.Select(i => i.ToDto()).ToList();
    }
}
