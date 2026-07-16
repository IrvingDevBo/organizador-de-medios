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
    Task<MediaItemDto> ClasificarAsync(int id, ClasificarRequest request);
    Task<MediaItemDto> MarcarPendienteAsync(int id);
    Task<MediaItemDto> CambiarEstrellasAsync(int id, EstrellasRequest request);
    Task EliminarAsync(int id);
    Task AbrirUbicacionAsync(int id);
    Task<MediaItemDto> ObtenerAsync(int id);

    /// <summary>v1.1 — Editar descripción desde la biblioteca, re-sincronizando etiquetas (RF-F06).</summary>
    Task<MediaItemDto> ActualizarDescripcionAsync(int id, ActualizarDescripcionRequest request);

    /// <summary>
    /// v1.1 — Convierte un link en video (RF-L04): guarda el archivo subido
    /// en la carpeta de la categoría, cambia tipo link→video, conserva la
    /// URL como origen y clasifica en una sola operación atómica.
    /// </summary>
    Task<MediaItemDto> ConvertirLinkAVideoAsync(
        int id, Stream archivo, string nombreArchivo, ClasificarRequest request);

    /// <summary>
    /// v1.2 — Igual que la anterior pero desde un archivo YA en disco (el
    /// que descargó yt-dlp al área temporal): se MUEVE a la carpeta de la
    /// categoría en lugar de copiarse (PRD descarga directa, RF-D04).
    /// </summary>
    Task<MediaItemDto> ConvertirLinkDesdeArchivoLocalAsync(
        int id, string rutaArchivoLocal, ClasificarRequest request);

    /// <summary>
    /// v1.3 — Obtiene y guarda la fecha de publicación de un link (RF-FP04).
    /// Devuelve el item actualizado y el estado ("obtenida"/"sin_fecha"/"fallo").
    /// El CancellationToken permite que el lote cancele la consulta en curso.
    /// </summary>
    Task<ResultadoFechaDto> ObtenerFechaPublicacionAsync(int id, CancellationToken ct = default);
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
    private readonly IEtiquetaService _etiquetas;
    private readonly IMetadataExtractor _metadatos;
    private readonly DescargaSettings _settings;
    private readonly IConfiguracionService _config; // v1.4: rutas inbox/papelera

    public MediaItemService(
        IUnitOfWork uow, IFileSystemService fs, IEtiquetaService etiquetas,
        IMetadataExtractor metadatos, IOptions<DescargaSettings> settings,
        IConfiguracionService config)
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
    private void LimpiarOrigenSiQuedoVacio(string rutaOriginal, Domain.Entities.Configuracion config)
    {
        var carpetaOrigen = Path.GetDirectoryName(rutaOriginal);
        if (carpetaOrigen is not null &&
            ConfiguracionService.EstaDentroDe(carpetaOrigen, config.RutaInbox))
        {
            try { _fs.LimpiarCarpetasVacias(carpetaOrigen, config.RutaInbox); }
            catch { /* limpieza cosmética: no debe romper la operación principal */ }
        }
    }

    public async Task<MediaItemDto> ObtenerAsync(int id)
    {
        var item = await _uow.Items.GetConEtiquetasAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");
        return item.ToDto();
    }

    /// <summary>Clasificar (RF-05/06) y también reclasificar (RF-12): misma lógica.
    /// v1.1: también guarda la descripción y sincroniza sus etiquetas (RF-F02).</summary>
    public async Task<MediaItemDto> ClasificarAsync(int id, ClasificarRequest request)
    {
        var item = await _uow.Items.GetConEtiquetasAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        var categoria = await _uow.Categorias.GetByIdAsync(request.CategoriaId)
            ?? throw new NotFoundException("La categoría seleccionada no existe.");

        if (item.Tipo == TipoItem.Link)
        {
            // Los links no se mueven físicamente: su ciclo de vida vive en la BD (PRD 5.3)
            item.CategoriaId = categoria.Id;
            item.Estrellas = request.Estrellas;
            AplicarDescripcion(item, request.Descripcion);
            await _etiquetas.SincronizarAsync(item); // v1.1: hashtags → etiquetas
            item.Estado = EstadoItem.Clasificado;
            item.FechaClasificacion = DateTime.UtcNow;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
            item.Categoria = categoria;
            return item.ToDto();
        }

        // --- Archivos: mover físicamente con garantías del PRD 8.4 ---
        if (item.RutaActual is null || !_fs.ArchivoExiste(item.RutaActual))
        {
            // Archivo desaparecido: marcar Faltante en lugar de fallar (PRD 8.4)
            item.Estado = EstadoItem.Faltante;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
            throw new ConflictException(
                "El archivo ya no existe en el disco; se marcó como faltante.");
        }

        if (!_fs.DirectorioExiste(categoria.Carpeta))
            _fs.CrearDirectorio(categoria.Carpeta);

        var rutaOriginal = item.RutaActual;
        string rutaNueva;
        try
        {
            // MoverArchivo maneja la colisión de nombres con sufijo (2), (3)...
            rutaNueva = _fs.MoverArchivo(rutaOriginal, categoria.Carpeta);
        }
        catch (IOException ex)
        {
            // Archivo en uso/bloqueado: error claro y el item queda en el inbox (PRD 8.4)
            throw new ConflictException(
                $"No se pudo mover \"{item.Nombre}\": el archivo está en uso o bloqueado. ({ex.Message})");
        }

        try
        {
            item.RutaActual = rutaNueva;
            item.Nombre = Path.GetFileName(rutaNueva); // por si se renombró con sufijo
            item.CategoriaId = categoria.Id;
            item.Estrellas = request.Estrellas;
            AplicarDescripcion(item, request.Descripcion);
            await _etiquetas.SincronizarAsync(item); // v1.1: hashtags → etiquetas
            item.Estado = EstadoItem.Clasificado;
            item.FechaClasificacion = DateTime.UtcNow;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
        }
        catch
        {
            // Movimiento atómico (PRD 8.4): si la BD falla, revertir el disco
            try { _fs.MoverArchivo(rutaNueva, Path.GetDirectoryName(rutaOriginal)!); }
            catch { /* si la reversión también falla, al menos no perdimos el archivo */ }
            throw;
        }

        // v1.4 (RF-REC03): recién ahora (BD confirmada) se limpia el origen
        LimpiarOrigenSiQuedoVacio(rutaOriginal, await _config.ObtenerRequeridaAsync());

        item.Categoria = categoria;
        return item.ToDto();
    }

    /// <summary>PRD 5.3: dejar un link en la cola de pendientes.</summary>
    public async Task<MediaItemDto> MarcarPendienteAsync(int id)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        if (item.Tipo != TipoItem.Link)
            throw new ConflictException("Solo los links pueden marcarse como pendientes.");

        item.Estado = EstadoItem.Pendiente;
        _uow.Items.Update(item);
        await _uow.SaveChangesAsync();
        return item.ToDto();
    }

    /// <summary>PRD 6.2: las estrellas son editables después, desde la biblioteca.</summary>
    public async Task<MediaItemDto> CambiarEstrellasAsync(int id, EstrellasRequest request)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        item.Estrellas = request.Estrellas;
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
    public async Task EliminarAsync(int id)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        string? rutaOriginal = null;
        if (item.Tipo != TipoItem.Link && item.RutaActual is not null &&
            _fs.ArchivoExiste(item.RutaActual))
        {
            var config = await _config.ObtenerRequeridaAsync();
            var carpetaPapelera = _config.RutaParaEliminarEfectiva(config);
            if (!_fs.DirectorioExiste(carpetaPapelera))
                _fs.CrearDirectorio(carpetaPapelera); // RF-DEL03

            try
            {
                rutaOriginal = item.RutaActual;
                // MoverArchivo maneja la colisión con sufijo (2) — nunca sobrescribe
                _fs.MoverArchivo(item.RutaActual, carpetaPapelera);
            }
            catch (IOException ex)
            {
                throw new ConflictException(
                    $"No se pudo eliminar \"{item.Nombre}\": el archivo está en uso. ({ex.Message})");
            }
        }

        _uow.Items.Remove(item);
        await _uow.SaveChangesAsync();

        // v1.4 (RF-REC03): si venía de una subcarpeta del inbox, limpiarla si quedó vacía
        if (rutaOriginal is not null)
            LimpiarOrigenSiQuedoVacio(rutaOriginal, await _config.ObtenerRequeridaAsync());
    }

    /// <summary>RF-15: abrir la ubicación del archivo en el explorador de Windows.</summary>
    public async Task AbrirUbicacionAsync(int id)
    {
        var item = await _uow.Items.GetByIdAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        if (item.RutaActual is null)
            throw new ConflictException("Este elemento no es un archivo en disco.");

        if (!_fs.ArchivoExiste(item.RutaActual))
        {
            item.Estado = EstadoItem.Faltante;
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
            throw new ConflictException("El archivo ya no existe en el disco; se marcó como faltante.");
        }

        _fs.AbrirEnExplorador(item.RutaActual);
    }

    // ─────────────────────────── v1.1 ───────────────────────────

    /// <summary>
    /// Convención para no perder datos al reclasificar (RF-12): null = no
    /// tocar la descripción existente; string vacío = borrarla a propósito.
    /// </summary>
    private static void AplicarDescripcion(MediaItem item, string? descripcion)
    {
        if (descripcion is null) return;
        item.Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
    }

    /// <summary>RF-F06: editar la descripción desde la biblioteca re-sincroniza las etiquetas.</summary>
    public async Task<MediaItemDto> ActualizarDescripcionAsync(int id, ActualizarDescripcionRequest request)
    {
        var item = await _uow.Items.GetConEtiquetasAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        // Aquí sí: null también borra (el usuario está editando explícitamente este campo)
        item.Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim();
        await _etiquetas.SincronizarAsync(item);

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
    public async Task<MediaItemDto> ConvertirLinkAVideoAsync(
        int id, Stream archivo, string nombreArchivo, ClasificarRequest request)
    {
        var (item, categoria) = await ValidarConversionAsync(id, nombreArchivo, request);

        if (!_fs.DirectorioExiste(categoria.Carpeta))
            _fs.CrearDirectorio(categoria.Carpeta);

        // 1º disco: escribir el stream subido con regla de colisión (nunca sobrescribir)
        var rutaFinal = await _fs.GuardarStreamAsync(archivo, categoria.Carpeta, nombreArchivo);
        return await FinalizarConversionAsync(item, categoria, rutaFinal, request);
    }

    /// <summary>v1.2 — Conversión desde el archivo que yt-dlp descargó al área temporal.</summary>
    public async Task<MediaItemDto> ConvertirLinkDesdeArchivoLocalAsync(
        int id, string rutaArchivoLocal, ClasificarRequest request)
    {
        var (item, categoria) = await ValidarConversionAsync(
            id, Path.GetFileName(rutaArchivoLocal), request);

        if (!_fs.ArchivoExiste(rutaArchivoLocal))
            throw new ConflictException("El archivo descargado ya no existe en el área temporal.");

        if (!_fs.DirectorioExiste(categoria.Carpeta))
            _fs.CrearDirectorio(categoria.Carpeta);

        // 1º disco: MOVER (no copiar) el archivo temporal a la carpeta destino
        var rutaFinal = _fs.MoverArchivo(rutaArchivoLocal, categoria.Carpeta);
        return await FinalizarConversionAsync(item, categoria, rutaFinal, request);
    }

    /// <summary>Validaciones comunes de la conversión link→video (ambas vías).</summary>
    private async Task<(MediaItem Item, Categoria Categoria)> ValidarConversionAsync(
        int id, string nombreArchivo, ClasificarRequest request)
    {
        var item = await _uow.Items.GetConEtiquetasAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        if (item.Tipo != TipoItem.Link)
            throw new ConflictException("Solo un link puede convertirse en video.");

        var categoria = await _uow.Categorias.GetByIdAsync(request.CategoriaId)
            ?? throw new NotFoundException("La categoría seleccionada no existe.");

        // v1 del PRD: solo video como adjunto. Un formato de video no
        // soportado se acepta igual (queda "no previsualizable", caso borde
        // del PRD); una imagen se rechaza (no-objetivo explícito).
        if (FormatosSoportados.ResolverTipo(nombreArchivo) == TipoItem.Imagen)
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
        MediaItem item, Categoria categoria, string rutaFinal, ClasificarRequest request)
    {
        try
        {
            item.Tipo = FormatosSoportados.ResolverTipo(rutaFinal); // video (o archivo si formato raro)
            item.UrlOrigen = item.Url;                  // trazabilidad (RF-L07)
            item.Url = null;                            // convención: la URL vive solo en UrlOrigen
            item.Nombre = Path.GetFileName(rutaFinal);  // por si hubo sufijo (2)
            item.RutaActual = rutaFinal;
            item.CategoriaId = categoria.Id;
            item.Estrellas = request.Estrellas;
            AplicarDescripcion(item, request.Descripcion);
            await _etiquetas.SincronizarAsync(item);
            item.Estado = EstadoItem.Clasificado;
            item.FechaClasificacion = DateTime.UtcNow;

            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
        }
        catch
        {
            // Revertir la copia escrita; el link queda como estaba (PRD: "ningún cambio parcial")
            try { _fs.EliminarArchivoDirecto(rutaFinal); } catch { /* no perder la excepción original */ }
            throw;
        }

        item.Categoria = categoria;
        return item.ToDto();
    }

    // ─────────────────────────── v1.3 ───────────────────────────

    /// <summary>
    /// RF-FP04: obtiene la fecha de publicación de un link (o de un video que
    /// nació como link, usando su UrlOrigen) y la persiste. Marca "consultado"
    /// solo si hubo respuesta definitiva (fecha o confirmación de que no hay);
    /// un fallo de red no marca, para poder reintentar (RF-FP07).
    /// </summary>
    public async Task<ResultadoFechaDto> ObtenerFechaPublicacionAsync(int id, CancellationToken ct = default)
    {
        var item = await _uow.Items.GetConEtiquetasAsync(id)
            ?? throw new NotFoundException("Elemento no encontrado.");

        var url = item.Url ?? item.UrlOrigen;
        if (url is null)
            throw new ConflictException("Este elemento no tiene una URL de la cual obtener la fecha.");

        // Timeout por consulta (Options) ENLAZADO con el token externo: así un
        // sitio colgado no bloquea, y el lote puede cancelar la consulta en curso.
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(_settings.MetadatosTimeoutSegundos));
        var resultado = await _metadatos.ObtenerFechaAsync(url, cts.Token);

        var estado = resultado.Estado switch
        {
            EstadoMetadatos.Obtenida => "obtenida",
            EstadoMetadatos.SinFecha => "sin_fecha",
            _ => "fallo"
        };

        if (resultado.Estado == EstadoMetadatos.Obtenida)
        {
            item.FechaPublicacion = resultado.Fecha;
            item.FechaPublicacionConsultada = true;
        }
        else if (resultado.Estado == EstadoMetadatos.SinFecha)
        {
            item.FechaPublicacionConsultada = true; // no reintentar en el lote
        }
        // Fallo: no se toca nada → reintentable

        if (resultado.Estado != EstadoMetadatos.Fallo)
        {
            _uow.Items.Update(item);
            await _uow.SaveChangesAsync();
        }

        return new ResultadoFechaDto(item.ToDto(), estado);
    }
}
