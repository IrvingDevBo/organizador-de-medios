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
    Task<List<MediaItemDto>> EscanearAsync();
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
    private readonly IConfiguracionService _config;

    public InboxService(IUnitOfWork uow, IFileSystemService fs, IConfiguracionService config)
    {
        _uow = uow;
        _fs = fs;
        _config = config;
    }

    public async Task<List<MediaItemDto>> EscanearAsync()
    {
        var config = await _config.ObtenerRequeridaAsync();
        if (!_fs.DirectorioExiste(config.RutaInbox))
            _fs.CrearDirectorio(config.RutaInbox);

        // v1.4 (RF-REC01): el listado ahora es RECURSIVO (todos los niveles).
        // RF-REC05: si la carpeta organizada o la de "Para eliminar" están
        // dentro del inbox, se excluyen — no re-escanear lo ya clasificado
        // ni lo descartado.
        var exclusiones = new[] { config.RutaOrganizado, _config.RutaParaEliminarEfectiva(config) };
        var archivosEnDisco = _fs.ListarArchivos(config.RutaInbox)
            .Where(ruta => !exclusiones.Any(ex => ConfiguracionService.EstaDentroDe(ruta, ex)))
            // v1.5: el marcador de espacio (.organizador-espacio) es de la app, no contenido
            .Where(ruta => !string.Equals(Path.GetFileName(ruta), ConfiguracionService.ArchivoMarcador,
                StringComparison.OrdinalIgnoreCase))
            .ToList();
        var itemsInbox = await _uow.Items.GetInboxAsync();

        // Índice por ruta para comparar disco vs BD sin recorrerlo N veces
        var rutasEnBd = itemsInbox
            .Where(i => i.RutaActual is not null)
            .ToDictionary(i => i.RutaActual!, i => i, StringComparer.OrdinalIgnoreCase);

        var huboCambios = false;

        // 1) Archivos nuevos en disco → alta en BD
        foreach (var ruta in archivosEnDisco)
        {
            if (rutasEnBd.ContainsKey(ruta)) continue;

            var nombre = Path.GetFileName(ruta);
            await _uow.Items.AddAsync(new MediaItem
            {
                Tipo = FormatosSoportados.ResolverTipo(nombre),
                Nombre = nombre,
                RutaActual = ruta,
                Estado = EstadoItem.Inbox,
                FechaIngreso = DateTime.UtcNow
            });
            huboCambios = true;
        }

        // 2) Items de archivo cuya ruta ya no existe → Faltante (RF-16)
        var rutasDisco = new HashSet<string>(archivosEnDisco, StringComparer.OrdinalIgnoreCase);
        foreach (var item in itemsInbox.Where(i => i.RutaActual is not null))
        {
            if (!rutasDisco.Contains(item.RutaActual!))
            {
                item.Estado = EstadoItem.Faltante;
                _uow.Items.Update(item);
                huboCambios = true;
            }
        }

        if (huboCambios) await _uow.SaveChangesAsync();

        // Devolver el inbox fresco (archivos + links), más antiguos primero
        var actualizado = await _uow.Items.GetInboxAsync();
        return actualizado
            .OrderBy(i => i.FechaIngreso)
            .Select(i => i.ToDto())
            .ToList();
    }
}
