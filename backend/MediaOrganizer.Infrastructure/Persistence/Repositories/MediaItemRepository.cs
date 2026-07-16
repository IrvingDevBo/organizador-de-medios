using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediaOrganizer.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repositorio concreto de items. Hereda el CRUD del genérico y agrega las
/// consultas del dominio. Las consultas usan LINQ, que EF traduce a SQL:
/// el filtrado ocurre EN la base de datos, no en memoria.
/// AsNoTracking en las consultas de solo lectura: EF no rastrea cambios de
/// esas entidades → menos memoria y más velocidad.
/// </summary>
public class MediaItemRepository : Repository<MediaItem>, IMediaItemRepository
{
    public MediaItemRepository(AppDbContext context) : base(context) { }

    public async Task<List<MediaItem>> GetInboxAsync() =>
        await Context.Items
            .Where(i => i.Estado == EstadoItem.Inbox)
            .ToListAsync();

    public async Task<List<MediaItem>> GetLinksPendientesAsync() =>
        await Context.Items
            .AsNoTracking()
            .Where(i => i.Tipo == TipoItem.Link && i.Estado == EstadoItem.Pendiente)
            .ToListAsync();

    public async Task<List<MediaItem>> BuscarClasificadosAsync(
        int? categoriaId, int? estrellasMin, TipoItem? tipo,
        List<string> terminos, List<string> etiquetas)
    {
        // Consulta componible: los Where solo se agregan si el filtro vino.
        // EF arma UNA sola sentencia SQL con las condiciones necesarias.
        var query = Context.Items
            .AsNoTracking()
            .Include(i => i.Categoria) // eager loading del nombre de categoría
            .Include(i => i.ItemEtiquetas).ThenInclude(ie => ie.Etiqueta) // v1.1: chips de etiquetas
            .Where(i => i.Estado == EstadoItem.Clasificado);

        if (categoriaId.HasValue)
            query = query.Where(i => i.CategoriaId == categoriaId.Value);

        if (estrellasMin.HasValue)
            query = query.Where(i => i.Estrellas >= estrellasMin.Value);

        if (tipo.HasValue)
            query = query.Where(i => i.Tipo == tipo.Value);

        // v1.1 (RF-B01/B02/B04): cada término debe aparecer (AND) en nombre,
        // descripción (columnas normalizadas, sin acentos) o URL.
        foreach (var t in terminos)
        {
            var termino = t; // evitar capturar la variable del foreach
            query = query.Where(i =>
                i.NombreNormalizado.Contains(termino) ||
                (i.DescripcionNormalizada != null && i.DescripcionNormalizada.Contains(termino)) ||
                (i.Url != null && i.Url.ToLower().Contains(termino)) ||
                (i.UrlOrigen != null && i.UrlOrigen.ToLower().Contains(termino)));
        }

        // v1.1 (RF-B03/B04): el item debe tener TODAS las etiquetas pedidas.
        // Cada Any() se traduce a un EXISTS sobre la tabla de unión.
        foreach (var e in etiquetas)
        {
            var tag = e;
            query = query.Where(i => i.ItemEtiquetas.Any(ie => ie.Etiqueta.Nombre == tag));
        }

        // Orden por fecha de clasificación: decisión explícita del PRD de
        // búsqueda (no-objetivo: ranking de relevancia en v1)
        return await query
            .OrderByDescending(i => i.FechaClasificacion)
            .ToListAsync();
    }

    // ─── v1.2: PRD "Links duplicados" ───

    public async Task<List<MediaItem>> GetPorUrlsNormalizadasAsync(List<string> urlsNormalizadas) =>
        await Context.Items
            .AsNoTracking()
            .Where(i => i.UrlNormalizada != null && urlsNormalizadas.Contains(i.UrlNormalizada))
            .ToListAsync();

    public async Task<List<MediaItem>> GetLinksSinClasificarAsync() =>
        await Context.Items
            .Where(i => i.Tipo == TipoItem.Link &&
                        (i.Estado == EstadoItem.Inbox || i.Estado == EstadoItem.Pendiente))
            .ToListAsync();

    public async Task<List<string>> GetUrlsNormalizadasExistentesAsync() =>
        await Context.Items
            .AsNoTracking()
            .Where(i => i.UrlNormalizada != null)
            .Select(i => i.UrlNormalizada!)
            .ToListAsync();

    // ─── v1.3: PRD "Fecha de publicación" ───

    public async Task<List<MediaItem>> GetLinksSinFechaAsync() =>
        await Context.Items
            .Where(i => i.Tipo == TipoItem.Link && i.Url != null && !i.FechaPublicacionConsultada)
            .OrderBy(i => i.FechaIngreso)
            .ToListAsync();

    /// <summary>v1.1: item con etiquetas cargadas, para sincronizar hashtags y mapear DTOs.</summary>
    public async Task<MediaItem?> GetConEtiquetasAsync(int id) =>
        await Context.Items
            .Include(i => i.Categoria)
            .Include(i => i.ItemEtiquetas).ThenInclude(ie => ie.Etiqueta)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task<MediaItem?> GetByRutaAsync(string ruta) =>
        await Context.Items.FirstOrDefaultAsync(i => i.RutaActual == ruta);

    public async Task<bool> ExisteLinkAsync(string url) =>
        await Context.Items.AnyAsync(i =>
            i.Tipo == TipoItem.Link &&
            i.Url == url &&
            i.Estado != EstadoItem.Clasificado);

    public async Task<int> ContarPorCategoriaAsync(int categoriaId) =>
        await Context.Items.CountAsync(i => i.CategoriaId == categoriaId);
}
