using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Enums;

namespace MediaOrganizer.Domain.Interfaces;

/// <summary>
/// CONCEPTO: Interface Segregation (la "I" de SOLID) sobre el repositorio genérico.
/// QUÉ: hereda el CRUD genérico de IRepository&lt;MediaItem&gt; y agrega SOLO
/// las consultas específicas que el dominio necesita para items.
/// POR QUÉ: los consumidores ven un contrato pequeño y expresivo en lugar de
/// exponer IQueryable o métodos que no aplican.
/// </summary>
public interface IMediaItemRepository : IRepository<MediaItem>
{
    /// <summary>Items con estado Inbox (archivos y links sin clasificar).</summary>
    Task<List<MediaItem>> GetInboxAsync();

    /// <summary>Links en la cola de pendientes (PRD 5.3).</summary>
    Task<List<MediaItem>> GetLinksPendientesAsync();

    /// <summary>
    /// Búsqueda con filtros de la biblioteca (RF-11, ampliada en v1.1 por el
    /// PRD de búsqueda): términos de texto (AND entre sí, sobre las columnas
    /// normalizadas + URL) y etiquetas exactas (AND, RF-B03/B04).
    /// </summary>
    Task<List<MediaItem>> BuscarClasificadosAsync(
        int? categoriaId, int? estrellasMin, TipoItem? tipo,
        List<string> terminos, List<string> etiquetas);

    /// <summary>Item con sus etiquetas cargadas (para sincronizar/mapear).</summary>
    Task<MediaItem?> GetConEtiquetasAsync(int id);

    // ─── v1.2: PRD "Links duplicados" ───

    /// <summary>Items existentes cuyas URL normalizadas estén en la lista (para detectar duplicados al ingresar).</summary>
    Task<List<MediaItem>> GetPorUrlsNormalizadasAsync(List<string> urlsNormalizadas);

    /// <summary>Todos los links sin clasificar (inbox + pendientes), para la limpieza de duplicados.</summary>
    Task<List<MediaItem>> GetLinksSinClasificarAsync();

    /// <summary>URLs normalizadas ya asignadas en el sistema (para el backfill de la migración).</summary>
    Task<List<string>> GetUrlsNormalizadasExistentesAsync();

    // ─── v1.3: PRD "Fecha de publicación" ───

    /// <summary>Links con URL cuya fecha de publicación aún no se ha consultado (para el lote, RF-FP05/FP07).</summary>
    Task<List<MediaItem>> GetLinksSinFechaAsync();

    /// <summary>Busca un item de archivo por su ruta actual en disco.</summary>
    Task<MediaItem?> GetByRutaAsync(string ruta);

    /// <summary>¿Existe ya un link con esta URL sin clasificar? (evita duplicar al pegar dos veces).</summary>
    Task<bool> ExisteLinkAsync(string url);

    Task<int> ContarPorCategoriaAsync(int categoriaId);
}
