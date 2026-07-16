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
            .Where(i => i.Status == ItemStatus.Inbox)
            .ToListAsync();

    public async Task<List<MediaItem>> GetPendingLinksAsync() =>
        await Context.Items
            .AsNoTracking()
            .Where(i => i.Type == ItemType.Link && i.Status == ItemStatus.Pending)
            .ToListAsync();

    public async Task<List<MediaItem>> SearchClassifiedAsync(
        int? categoryId, int? minStars, ItemType? type,
        List<string> terms, List<string> tags)
    {
        // Consulta componible: los Where solo se agregan si el filtro vino.
        // EF arma UNA sola sentencia SQL con las condiciones necesarias.
        var query = Context.Items
            .AsNoTracking()
            .Include(i => i.Category) // eager loading del nombre de categoría
            .Include(i => i.ItemTags).ThenInclude(ie => ie.Tag) // v1.1: chips de etiquetas
            .Where(i => i.Status == ItemStatus.Classified);

        if (categoryId.HasValue)
            query = query.Where(i => i.CategoryId == categoryId.Value);

        if (minStars.HasValue)
            query = query.Where(i => i.Stars >= minStars.Value);

        if (type.HasValue)
            query = query.Where(i => i.Type == type.Value);

        // v1.1 (RF-B01/B02/B04): cada término debe aparecer (AND) en nombre,
        // descripción (columnas normalizadas, sin acentos) o URL.
        foreach (var t in terms)
        {
            var term = t; // evitar capturar la variable del foreach
            query = query.Where(i =>
                i.NormalizedName.Contains(term) ||
                (i.NormalizedDescription != null && i.NormalizedDescription.Contains(term)) ||
                (i.Url != null && i.Url.ToLower().Contains(term)) ||
                (i.SourceUrl != null && i.SourceUrl.ToLower().Contains(term)));
        }

        // v1.1 (RF-B03/B04): el item debe tener TODAS las etiquetas pedidas.
        // Cada Any() se traduce a un EXISTS sobre la tabla de unión.
        foreach (var e in tags)
        {
            var tag = e;
            query = query.Where(i => i.ItemTags.Any(ie => ie.Tag.Name == tag));
        }

        // Orden por fecha de clasificación: decisión explícita del PRD de
        // búsqueda (no-objetivo: ranking de relevancia en v1)
        return await query
            .OrderByDescending(i => i.ClassifiedAt)
            .ToListAsync();
    }

    // ─── v1.2: PRD "Links duplicados" ───

    public async Task<List<MediaItem>> GetByNormalizedUrlsAsync(List<string> urlsNormalizadas) =>
        await Context.Items
            .AsNoTracking()
            .Where(i => i.NormalizedUrl != null && urlsNormalizadas.Contains(i.NormalizedUrl))
            .ToListAsync();

    public async Task<List<MediaItem>> GetUnclassifiedLinksAsync() =>
        await Context.Items
            .Where(i => i.Type == ItemType.Link &&
                        (i.Status == ItemStatus.Inbox || i.Status == ItemStatus.Pending))
            .ToListAsync();

    public async Task<List<string>> GetExistingNormalizedUrlsAsync() =>
        await Context.Items
            .AsNoTracking()
            .Where(i => i.NormalizedUrl != null)
            .Select(i => i.NormalizedUrl!)
            .ToListAsync();

    // ─── v1.3: PRD "Fecha de publicación" ───

    public async Task<List<MediaItem>> GetLinksWithoutDateAsync() =>
        await Context.Items
            .Where(i => i.Type == ItemType.Link && i.Url != null && !i.PublishedAtChecked)
            .OrderBy(i => i.AddedAt)
            .ToListAsync();

    /// <summary>v1.1: item con etiquetas cargadas, para sincronizar hashtags y mapear DTOs.</summary>
    public async Task<MediaItem?> GetWithTagsAsync(int id) =>
        await Context.Items
            .Include(i => i.Category)
            .Include(i => i.ItemTags).ThenInclude(ie => ie.Tag)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task<MediaItem?> GetByPathAsync(string path) =>
        await Context.Items.FirstOrDefaultAsync(i => i.CurrentPath == path);

    public async Task<bool> LinkExistsAsync(string url) =>
        await Context.Items.AnyAsync(i =>
            i.Type == ItemType.Link &&
            i.Url == url &&
            i.Status != ItemStatus.Classified);

    public async Task<int> CountByCategoryAsync(int categoriaId) =>
        await Context.Items.CountAsync(i => i.CategoryId == categoriaId);
}
