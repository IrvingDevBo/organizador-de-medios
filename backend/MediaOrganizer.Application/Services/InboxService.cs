using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Application.Mapping;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface IInboxService
{
    Task<List<MediaItemDto>> ScanAsync();
}

/// <summary>
/// RF-02: escanea la carpeta inbox y la SINCRONIZA con la base de datos:
///  - archivo nuevo en disco → se registra como item en estado Inbox;
///  - item de archivo en BD cuyo archivo ya no existe → se marca Faltante
///    (RF-16: detección de inconsistencias, el disco es la fuente de verdad).
/// Los links también viven en el inbox pero solo en BD (PRD 5.3).
/// </summary>
public class InboxService : IInboxService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileSystemService _fs;
    private readonly ISettingsService _config;

    public InboxService(IUnitOfWork uow, IFileSystemService fs, ISettingsService config)
    {
        _uow = uow;
        _fs = fs;
        _config = config;
    }

    public async Task<List<MediaItemDto>> ScanAsync()
    {
        var config = await _config.GetRequiredAsync();
        if (!_fs.DirectoryExists(config.InboxPath))
            _fs.CreateDirectory(config.InboxPath);

        // v1.4 (RF-REC01): el listado ahora es RECURSIVO (todos los niveles).
        // RF-REC05: si la carpeta organizada o la de "Para eliminar" están
        // dentro del inbox, se excluyen — no re-escanear lo ya clasificado
        // ni lo descartado.
        var exclusions = new[] { config.OrganizedPath, _config.EffectiveToDeletePath(config) };
        var filesOnDisk = _fs.ListFiles(config.InboxPath)
            .Where(path => !exclusions.Any(ex => SettingsService.IsInside(path, ex)))
            // v1.5: el marcador de espacio (.organizador-espacio) es de la app, no contenido
            .Where(path => !string.Equals(Path.GetFileName(path), SettingsService.MarkerFile,
                StringComparison.OrdinalIgnoreCase))
            .ToList();
        var itemsInbox = await _uow.Items.GetInboxAsync();

        // Índice por ruta para comparar disco vs BD sin recorrerlo N veces
        var pathsInDb = itemsInbox
            .Where(i => i.CurrentPath is not null)
            .ToDictionary(i => i.CurrentPath!, i => i, StringComparer.OrdinalIgnoreCase);

        var changed = false;

        // 1) Files nuevos en disco → alta en BD
        foreach (var path in filesOnDisk)
        {
            if (pathsInDb.ContainsKey(path)) continue;

            var name = Path.GetFileName(path);
            await _uow.Items.AddAsync(new MediaItem
            {
                Type = SupportedFormats.ResolveType(name),
                Name = name,
                CurrentPath = path,
                Status = ItemStatus.Inbox,
                AddedAt = DateTime.UtcNow
            });
            changed = true;
        }

        // 2) Items de archivo cuya ruta ya no existe → Faltante (RF-16)
        var diskPaths = new HashSet<string>(filesOnDisk, StringComparer.OrdinalIgnoreCase);
        foreach (var item in itemsInbox.Where(i => i.CurrentPath is not null))
        {
            if (!diskPaths.Contains(item.CurrentPath!))
            {
                item.Status = ItemStatus.Missing;
                _uow.Items.Update(item);
                changed = true;
            }
        }

        if (changed) await _uow.SaveChangesAsync();

        // Devolver el inbox fresco (archivos + links), más antiguos primero
        var refreshed = await _uow.Items.GetInboxAsync();
        return refreshed
            .OrderBy(i => i.AddedAt)
            .Select(i => i.ToDto())
            .ToList();
    }
}
