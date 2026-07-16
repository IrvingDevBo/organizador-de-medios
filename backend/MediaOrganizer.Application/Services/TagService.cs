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
        var list = await _uow.Tags.ListWithCountAsync();
        return list
            .Where(x => x.Count > 0)
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Tag.Name)
            .Select(x => new TagDto(x.Tag.Name, x.Tag.Display, x.Count))
            .ToList();
    }

    public async Task SyncAsync(MediaItem item)
    {
        // El item debe venir con ItemTags cargadas (GetWithTagsAsync)
        var desired = HashtagExtractor.Extract(item.Description);
        var desiredNames = desired.Select(d => d.Name).ToHashSet();

        // 1) Remove las asociaciones cuyo hashtag ya no está en el texto
        var obsolete = item.ItemTags
            .Where(ie => !desiredNames.Contains(ie.Tag.Name))
            .ToList();
        foreach (var s in obsolete) item.ItemTags.Remove(s);

        // 2) Agregar las nuevas (creando la etiqueta global si no existía)
        var current = item.ItemTags.Select(ie => ie.Tag.Name).ToHashSet();
        foreach (var (name, display) in desired)
        {
            if (current.Contains(name)) continue;

            var tag = await _uow.Tags.GetByNameAsync(name);
            if (tag is null)
            {
                tag = new Tag { Name = name, Display = display };
                await _uow.Tags.AddAsync(tag);
            }
            item.ItemTags.Add(new ItemTag { Item = item, Tag = tag });
        }
    }
}
