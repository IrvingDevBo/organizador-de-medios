using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediaOrganizer.Infrastructure.Persistence.Repositories;

public class CategoriaRepository : Repository<Categoria>, ICategoriaRepository
{
    public CategoriaRepository(AppDbContext context) : base(context) { }

    public async Task<Categoria?> GetByNombreAsync(string nombre) =>
        await Context.Categorias.FirstOrDefaultAsync(c => c.Nombre.ToLower() == nombre.ToLower());
}

public class UsuarioRepository : Repository<Usuario>, IUsuarioRepository
{
    public UsuarioRepository(AppDbContext context) : base(context) { }

    public async Task<Usuario?> GetByEmailAsync(string email) =>
        await Context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
}

public class ConfiguracionRepository : Repository<Configuracion>, IConfiguracionRepository
{
    public ConfiguracionRepository(AppDbContext context) : base(context) { }

    public async Task<Configuracion?> GetAsync() =>
        await Context.Configuraciones.FirstOrDefaultAsync();
}

/// <summary>v1.1 — repositorio de etiquetas (PRD formato híbrido).</summary>
public class EtiquetaRepository : Repository<Etiqueta>, IEtiquetaRepository
{
    public EtiquetaRepository(AppDbContext context) : base(context) { }

    public async Task<Etiqueta?> GetByNombreAsync(string nombreNormalizado) =>
        await Context.Etiquetas.FirstOrDefaultAsync(e => e.Nombre == nombreNormalizado);

    public async Task<List<(Etiqueta Etiqueta, int Conteo)>> ListarConConteoAsync()
    {
        // La proyección con Count se traduce a un GROUP BY/COUNT en SQL:
        // el conteo lo hace la base de datos, no la memoria.
        var lista = await Context.Etiquetas
            .AsNoTracking()
            .Select(e => new { Etiqueta = e, Conteo = e.ItemEtiquetas.Count })
            .ToListAsync();

        return lista.Select(x => (x.Etiqueta, x.Conteo)).ToList();
    }
}
