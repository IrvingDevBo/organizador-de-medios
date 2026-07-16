using MediaOrganizer.Domain.Interfaces;
using MediaOrganizer.Infrastructure.Persistence.Repositories;

namespace MediaOrganizer.Infrastructure.Persistence;

/// <summary>
/// Implementación del Unit of Work: agrupa los repositorios sobre el MISMO
/// DbContext (inyectado, Scoped = uno por request) y confirma todo junto en
/// SaveChangesAsync. EF Core envuelve ese SaveChanges en una transacción:
/// o se guardan todos los cambios del request, o ninguno.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public IMediaItemRepository Items { get; }
    public ICategoriaRepository Categorias { get; }
    public IUsuarioRepository Usuarios { get; }
    public IConfiguracionRepository Configuracion { get; }
    public IEtiquetaRepository Etiquetas { get; } // v1.1

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        Items = new MediaItemRepository(context);
        Categorias = new CategoriaRepository(context);
        Usuarios = new UsuarioRepository(context);
        Configuracion = new ConfiguracionRepository(context);
        Etiquetas = new EtiquetaRepository(context); // v1.1
    }

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
