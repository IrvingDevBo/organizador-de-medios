using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Fechas;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Application.Mapping;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Application.Services;

public interface IMediaItemService
{
    Task<MediaItemDto> ClassifyAsync(int id, ClassifyRequest request);
    Task<MediaItemDto> MarkPendingAsync(int id);
    Task<MediaItemDto> ChangeStarsAsync(int id, StarsRequest request);
    Task DeleteAsync(int id);
    Task OpenLocationAsync(int id);
    Task<MediaItemDto> GetAsync(int id);

    /// <summary>v1.1 — Editar descripción desde la biblioteca, re-sincronizando etiquetas (RF-F06).</summary>
    Task<MediaItemDto> UpdateDescriptionAsync(int id, UpdateDescriptionRequest request);

    /// <summary>
    /// v1.1 — Convierte un link en video (RF-L04): guarda el archivo subido
    /// en la carpeta de la categoría, cambia tipo link→video, conserva la
    /// URL como origen y clasifica en una sola operación atómica.
    /// </summary>
    Task<MediaItemDto> ConvertLinkToVideoAsync(
        int id, Stream archivo, string nombreFile, ClassifyRequest request);

    /// <summary>
    /// v1.2 — Igual que la anterior pero desde un archivo YA en disco (el
    /// que descargó yt-dlp al área temporal): se MUEVE a la carpeta de la
    /// categoría en lugar de copiarse (PRD descarga directa, RF-D04).
    /// </summary>
    Task<MediaItemDto> ConvertLinkFromLocalFileAsync(
        int id, string rutaFileLocal, ClassifyRequest request);

    /// <summary>
    /// v1.3 — Obtiene y guarda la fecha de publicación de un link (RF-FP04).
    /// Devuelve el item actualizado y el estado ("obtenida"/"sin_fecha"/"fallo").
    /// El CancellationToken permite que el lote cancele la consulta en curso.
    /// </summary>
    Task<PublishedDateResultDto> ObtenerPublishedAtAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Operaciones sobre un item individual. Aquí vive la regla más delicada
/// del PRD (8.4, movimiento atómico): al clasificar un archivo PRIMERO se
/// mueve en disco y SOLO si eso tiene éxito se escribe en la BD; si la BD
/// falla, se revierte el movimiento. Nunca se sobrescribe un archivo
/// existente (el renombrado con sufijo lo hace FileSystemService).
/// </summary>
public class MediaItemService : IMediaItemService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileSystemService _fs;
    private readonly ITagService _etiquetas;
    private readonly IMetadataExtractor _metadatos;
    private readonly DownloadSettings _settings;
    private readonly ISettingsService _config; // v1.4: rutas inbox/papelera

    public MediaItemService(
        IUnitOfWork uow, IFileSystemService fs, ITagService etiquetas,
        IMetadataExtractor metadatos, IOptions<DownloadSettings> settings,
        ISettingsService config)
    {
        _uow = uow;
        _fs = fs;
        _etiquetas = etiquetas;
        _metadatos = metadatos;
        _settings = settings.Value;
        _config = config;
    }

    /// <summary>
    /// v1.4 (RF-REC03): si el archivo venía de DENTRO del inbox, borra su
    /// subcarpeta de origen si quedó vacía (y las vacías hacia arriba, sin
    /// pasar la raíz del inbox). Se llama DESPUÉS de confirmar la BD, para
    /// que un rollback (mover el archivo de vuelta) aún tenga su carpeta.
    /// </summary>
    private void LimpiarOrigenSiQuedoVacio(string rutaOriginal, Domain.Entities.Settings config)
    {
        var carpetaOrigen = Path.GetDirectoryName(rutaOriginal);
        if (carpetaOrigen is not null &&
            SettingsService.IsInside(carpetaOrigen, config.InboxPath))
        {
            try { _fs.CleanEmptyFolders(carpetaOrigen, config.InboxPath); }
            catch { /* limpieza cosmética: no debe romper la operación principal */ }
        }
    }

    public async Task<MediaItemDto> GetAsync(int id)
    {
        var item = await _uow.Items.GetWithTagsAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");
        return item.ToDto();
    }

    /// <summary>Clasificar (RF-05/06) y también reclasificar (RF-12): misma lógica.
    /// v1.1: también guarda la descripción y sincroniza sus etiquetas (RF-F02).</summary>
    public async Task<MediaItemDto> ClassifyAsync(int id, ClassifyRequest request)
    {
        var item = await _uow.Items.GetWithTagsAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        var categoria = await _uow.Categories.GetByIdAsync(request.CategoryId)
            ?? throw new NotFoundException("La categoría seleccionada no existe.");

        if (item.Type == ItemType.Link)
        {
            // Los links no se mueven físicamente: su ciclo de vida vive en la BD (PRD 5.3)
            item.CategoryId = categoria.Id;
            item.Stars = request.Stars;
            AplicarDescription(item, request.Description);
            await _etiquetas.SyncAsync(item); // v1.1: hashtags → etiquetas
            item.Status = ItemStatus.Classified;
            item.ClassifiedAt = DateTime.UtcNow;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
            item.Category = categoria;
            return item.ToDto();
        }

        // --- Files: mover físicamente con garantías del PRD 8.4 ---
        if (item.CurrentPath is null || !_fs.FileExists(item.CurrentPath))
        {
            // Archivo desaparecido: marcar Faltante en lugar de fallar (PRD 8.4)
            item.Status = ItemStatus.Missing;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
            throw new ConflictException(
                "El archivo ya no existe en el disco; se marcó como faltante.");
        }

        if (!_fs.DirectoryExists(categoria.Folder))
            _fs.CreateDirectory(categoria.Folder);

        var rutaOriginal = item.CurrentPath;
        string rutaNueva;
        try
        {
            // MoveFile maneja la colisión de nombres con sufijo (2), (3)...
            rutaNueva = _fs.MoveFile(rutaOriginal, categoria.Folder);
        }
        catch (IOException ex)
        {
            // Archivo en uso/bloqueado: error claro y el item queda en el inbox (PRD 8.4)
            throw new ConflictException(
                $"No se pudo mover \"{item.Name}\": el archivo está en uso o bloqueado. ({ex.Message})");
        }

        try
        {
            item.CurrentPath = rutaNueva;
            item.Name = Path.GetFileName(rutaNueva); // por si se renombró con sufijo
            item.CategoryId = categoria.Id;
            item.Stars = request.Stars;
            AplicarDescription(item, request.Description);
            await _etiquetas.SyncAsync(item); // v1.1: hashtags → etiquetas
            item.Status = ItemStatus.Classified;
            item.ClassifiedAt = DateTime.UtcNow;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
        }
        catch
        {
            // Movimiento atómico (PRD 8.4): si la BD falla, revertir el disco
            try { _fs.MoveFile(rutaNueva, Path.GetDirectoryName(rutaOriginal)!); }
            catch { /* si la reversión también falla, al menos no perdimos el archivo */ }
            throw;
        }

        // v1.4 (RF-REC03): recién ahora (BD confirmada) se limpia el origen
        LimpiarOrigenSiQuedoVacio(rutaOriginal, await _config.GetRequiredAsync());

        item.Category = categoria;
        return item.ToDto();
    }

    /// <summary>PRD 5.3: dejar un link en la cola de pendientes.</summary>
    public async Task<MediaItemDto> MarkPendingAsync(int id)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        if (item.Type != ItemType.Link)
            throw new ConflictException("Solo los links pueden marcarse como pendientes.");

        item.Status = ItemStatus.Pending;
        _uow.Items.Update(item);
        await _uow.SaveChangesAsync();
        return item.ToDto();
    }

    /// <summary>PRD 6.2: las estrellas son editables después, desde la biblioteca.</summary>
    public async Task<MediaItemDto> ChangeStarsAsync(int id, StarsRequest request)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        item.Stars = request.Stars;
        _uow.Items.Update(item);
        await _uow.SaveChangesAsync();
        return item.ToDto();
    }

    /// <summary>
    /// RF-13, redefinido en v1.4 (RF-DEL01): eliminar un ARCHIVO ya no lo
    /// manda a la Papelera de Windows, sino que lo MUEVE a la carpeta
    /// "Para eliminar" de la app, donde el usuario lo borra manualmente
    /// cuando quiera. Sigue sin existir el borrado permanente automático.
    /// Los links no tienen archivo: solo se borra su registro (RF-DEL05).
    /// </summary>
    public async Task DeleteAsync(int id)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        string? rutaOriginal = null;
        if (item.Type != ItemType.Link && item.CurrentPath is not null &&
            _fs.FileExists(item.CurrentPath))
        {
            var config = await _config.GetRequiredAsync();
            var carpetaPapelera = _config.ToDeletePathEfectiva(config);
            if (!_fs.DirectoryExists(carpetaPapelera))
                _fs.CreateDirectory(carpetaPapelera); // RF-DEL03

            try
            {
                rutaOriginal = item.CurrentPath;
                // MoveFile maneja la colisión con sufijo (2) — nunca sobrescribe
                _fs.MoveFile(item.CurrentPath, carpetaPapelera);
            }
            catch (IOException ex)
            {
                throw new ConflictException(
                    $"No se pudo eliminar \"{item.Name}\": el archivo está en uso. ({ex.Message})");
            }
        }

        _uow.Items.Remove(item);
        await _uow.SaveChangesAsync();

        // v1.4 (RF-REC03): si venía de una subcarpeta del inbox, limpiarla si quedó vacía
        if (rutaOriginal is not null)
            LimpiarOrigenSiQuedoVacio(rutaOriginal, await _config.GetRequiredAsync());
    }

    /// <summary>RF-15: abrir la ubicación del archivo en el explorador de Windows.</summary>
    public async Task OpenLocationAsync(int id)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        if (item.CurrentPath is null)
            throw new ConflictException("Este elemento no es un archivo en disco.");

        if (!_fs.FileExists(item.CurrentPath))
        {
            item.Status = ItemStatus.Missing;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
            throw new ConflictException("El archivo ya no existe en el disco; se marcó como faltante.");
        }

        _fs.OpenInExplorer(item.CurrentPath);
    }

    // ─────────────────────────── v1.1 ───────────────────────────

    /// <summary>
    /// Convención para no perder datos al reclasificar (RF-12): null = no
    /// tocar la descripción existente; string vacío = borrarla a propósito.
    /// </summary>
    private static void AplicarDescription(MediaItem item, string? descripcion)
    {
        if (descripcion is null) return;
        item.Description = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
    }

    /// <summary>RF-F06: editar la descripción desde la biblioteca re-sincroniza las etiquetas.</summary>
    public async Task<MediaItemDto> UpdateDescriptionAsync(int id, UpdateDescriptionRequest request)
    {
        var item = await _uow.Items.GetWithTagsAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        // Aquí sí: null también borra (el usuario está editando explícitamente este campo)
        item.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        await _etiquetas.SyncAsync(item);

        _uow.Items.Update(item);
        await _uow.SaveChangesAsync();
        return item.ToDto();
    }

    /// <summary>
    /// PRD "Convertir link en video" (RF-L04). Orden deliberado, igual que
    /// el movimiento atómico del PRD principal 8.4:
    ///   1º escribir el archivo en la carpeta de la categoría (disco),
    ///   2º actualizar la BD (tipo, ruta, url_origen, clasificación);
    ///   si la BD falla, se borra la copia recién escrita (el original del
    ///   usuario nunca se toca, porque llegó como stream subido).
    /// Si algo falla antes de confirmar, el link queda intacto (caso borde
    /// "el usuario cancela / falla el movimiento" del PRD).
    /// </summary>
    public async Task<MediaItemDto> ConvertLinkToVideoAsync(
        int id, Stream archivo, string nombreFile, ClassifyRequest request)
    {
        var (item, categoria) = await ValidarConversionAsync(id, nombreFile, request);

        if (!_fs.DirectoryExists(categoria.Folder))
            _fs.CreateDirectory(categoria.Folder);

        // 1º disco: escribir el stream subido con regla de colisión (nunca sobrescribir)
        var rutaFinal = await _fs.SaveStreamAsync(archivo, categoria.Folder, nombreFile);
        return await FinalizarConversionAsync(item, categoria, rutaFinal, request);
    }

    /// <summary>v1.2 — Conversión desde el archivo que yt-dlp descargó al área temporal.</summary>
    public async Task<MediaItemDto> ConvertLinkFromLocalFileAsync(
        int id, string rutaFileLocal, ClassifyRequest request)
    {
        var (item, categoria) = await ValidarConversionAsync(
            id, Path.GetFileName(rutaFileLocal), request);

        if (!_fs.FileExists(rutaFileLocal))
            throw new ConflictException("El archivo descargado ya no existe en el área temporal.");

        if (!_fs.DirectoryExists(categoria.Folder))
            _fs.CreateDirectory(categoria.Folder);

        // 1º disco: MOVER (no copiar) el archivo temporal a la carpeta destino
        var rutaFinal = _fs.MoveFile(rutaFileLocal, categoria.Folder);
        return await FinalizarConversionAsync(item, categoria, rutaFinal, request);
    }

    /// <summary>Validaciones comunes de la conversión link→video (ambas vías).</summary>
    private async Task<(MediaItem Item, Category Category)> ValidarConversionAsync(
        int id, string nombreFile, ClassifyRequest request)
    {
        var item = await _uow.Items.GetWithTagsAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        if (item.Type != ItemType.Link)
            throw new ConflictException("Solo un link puede convertirse en video.");

        var categoria = await _uow.Categories.GetByIdAsync(request.CategoryId)
            ?? throw new NotFoundException("La categoría seleccionada no existe.");

        // v1 del PRD: solo video como adjunto. Un formato de video no
        // soportado se acepta igual (queda "no previsualizable", caso borde
        // del PRD); una imagen se rechaza (no-objetivo explícito).
        if (SupportedFormats.ResolveType(nombreFile) == ItemType.Image)
            throw new ConflictException(
                "En esta versión solo se puede adjuntar un VIDEO a un link (las imágenes quedan para una versión futura).");

        return (item, categoria);
    }

    /// <summary>
    /// Núcleo compartido de la conversión (regla 8.4 del PRD principal):
    /// el archivo YA está en su destino; aquí va el 2º paso (BD) con
    /// reversión del disco si la BD falla — "ningún cambio parcial".
    /// </summary>
    private async Task<MediaItemDto> FinalizarConversionAsync(
        MediaItem item, Category categoria, string rutaFinal, ClassifyRequest request)
    {
        try
        {
            item.Type = SupportedFormats.ResolveType(rutaFinal); // video (o archivo si formato raro)
            item.SourceUrl = item.Url;                  // trazabilidad (RF-L07)
            item.Url = null;                            // convención: la URL vive solo en SourceUrl
            item.Name = Path.GetFileName(rutaFinal);  // por si hubo sufijo (2)
            item.CurrentPath = rutaFinal;
            item.CategoryId = categoria.Id;
            item.Stars = request.Stars;
            AplicarDescription(item, request.Description);
            await _etiquetas.SyncAsync(item);
            item.Status = ItemStatus.Classified;
            item.ClassifiedAt = DateTime.UtcNow;

            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
        }
        catch
        {
            // Revertir la copia escrita; el link queda como estaba (PRD: "ningún cambio parcial")
            try { _fs.DeleteFileDirect(rutaFinal); } catch { /* no perder la excepción original */ }
            throw;
        }

        item.Category = categoria;
        return item.ToDto();
    }

    // ─────────────────────────── v1.3 ───────────────────────────

    /// <summary>
    /// RF-FP04: obtiene la fecha de publicación de un link (o de un video que
    /// nació como link, usando su SourceUrl) y la persiste. Marca "consultado"
    /// solo si hubo respuesta definitiva (fecha o confirmación de que no hay);
    /// un fallo de red no marca, para poder reintentar (RF-FP07).
    /// </summary>
    public async Task<PublishedDateResultDto> ObtenerPublishedAtAsync(int id, CancellationToken ct = default)
    {
        var item = await _uow.Items.GetWithTagsAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        var url = item.Url ?? item.SourceUrl;
        if (url is null)
            throw new ConflictException("Este elemento no tiene una URL de la cual obtener la fecha.");

        // Timeout por consulta (Options) ENLAZADO con el token externo: así un
        // sitio colgado no bloquea, y el lote puede cancelar la consulta en curso.
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(_settings.MetadataTimeoutSeconds));
        var resultado = await _metadatos.GetDateAsync(url, cts.Token);

        var estado = resultado.Status switch
        {
            MetadataStatus.Obtenida => "obtenida",
            MetadataStatus.WithoutDate => "sin_fecha",
            _ => "fallo"
        };

        if (resultado.Status == MetadataStatus.Obtenida)
        {
            item.PublishedAt = resultado.Fecha;
            item.PublishedAtChecked = true;
        }
        else if (resultado.Status == MetadataStatus.WithoutDate)
        {
            item.PublishedAtChecked = true; // no reintentar en el lote
        }
        // Fallo: no se toca nada → reintentable

        if (resultado.Status != MetadataStatus.Fallo)
        {
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
        }

        return new PublishedDateResultDto(item.ToDto(), estado);
    }
}
