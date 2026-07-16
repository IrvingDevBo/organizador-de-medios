using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.DTOs.Tags;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface ITagService
{
    Task<List<TagDto>> ListAsync();

    /// <summary>
    /// Sincroniza las etiquetas de un item con los hashtags de su
    /// descripción (RF-F02 al clasificar, RF-F06 al editar). El texto es la
    /// fuente de verdad: hashtag quitado del texto = etiqueta quitada.
    /// NO llama SaveChanges: participa de la transacción del caso de uso
    /// que lo invoque (Unit of Work).
    /// </summary>
    Task SyncAsync(MediaItem item);
}

/// <summary>
/// v1.1 — PRD "Formato híbrido de descripción".
/// Administra el ciclo de vida de las etiquetas globales.
/// </summary>
public class TagService : ITagService
{
    private readonly IUnitOfWork _uow;

    public TagService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<List<TagDto>> ListAsync()
    {
        var lista = await _uow.Tags.ListWithCountAsync();
        return lista
            .Where(x => x.Count > 0)
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Tag.Name)
            .Select(x => new TagDto(x.Tag.Name, x.Tag.Display, x.Count))
            .ToList();
    }

    public async Task SyncAsync(MediaItem item)
    {
        // El item debe venir con ItemTags cargadas (GetWithTagsAsync)
        var deseadas = HashtagExtractor.Extract(item.Description);
        var nombresDeseados = deseadas.Select(d => d.Name).ToHashSet();

        // 1) Remove las asociaciones cuyo hashtag ya no está en el texto
        var sobrantes = item.ItemTags
            .Where(ie => !nombresDeseados.Contains(ie.Tag.Name))
            .ToList();
        foreach (var s in sobrantes) item.ItemTags.Remove(s);

        // 2) Agregar las nuevas (creando la etiqueta global si no existía)
        var actuales = item.ItemTags.Select(ie => ie.Tag.Name).ToHashSet();
        foreach (var (nombre, display) in deseadas)
        {
            if (actuales.Contains(nombre)) continue;

            var etiqueta = await _uow.Tags.GetByNameAsync(nombre);
            if (etiqueta is null)
            {
                etiqueta = new Tag { Name = nombre, Display = display };
                await _uow.Tags.AddAsync(etiqueta);
            }
            item.ItemTags.Add(new ItemTag { Item = item, Tag = etiqueta });
        }
    }
}
