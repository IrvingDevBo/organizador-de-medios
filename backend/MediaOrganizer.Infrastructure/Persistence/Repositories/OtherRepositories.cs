using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediaOrganizer.Infrastructure.Persistence.Repositories;

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(AppDbContext context) : base(context) { }

    public async Task<Category?> GetByNameAsync(string nombre) =>
        await Context.Categories.FirstOrDefaultAsync(c => c.Name.ToLower() == nombre.ToLower());
}

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context) { }

    public async Task<User?> GetByEmailAsync(string email) =>
        await Context.Users.FirstOrDefaultAsync(u => u.Email == email);
}

public class SettingsRepository : Repository<Settings>, ISettingsRepository
{
    public SettingsRepository(AppDbContext context) : base(context) { }

    public async Task<Settings?> GetAsync() =>
        await Context.Settings.FirstOrDefaultAsync();
}

/// <summary>v1.1 — repositorio de etiquetas (PRD formato híbrido).</summary>
public class TagRepository : Repository<Tag>, ITagRepository
{
    public TagRepository(AppDbContext context) : base(context) { }

    public async Task<Tag?> GetByNameAsync(string nombreNormalizado) =>
        await Context.Tags.FirstOrDefaultAsync(e => e.Name == nombreNormalizado);

    public async Task<List<(Tag Tag, int Count)>> ListWithCountAsync()
    {
        // La proyección con Count se traduce a un GROUP BY/COUNT en SQL:
        // el conteo lo hace la base de datos, no la memoria.
        var list = await Context.Tags
            .AsNoTracking()
            .Select(e => new { Tag = e, Count = e.ItemTags.Count })
            .ToListAsync();

        return list.Select(x => (x.Tag, x.Count)).ToList();
    }
}
