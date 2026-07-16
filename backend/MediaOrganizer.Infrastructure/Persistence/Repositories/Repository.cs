using MediaOrganizer.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediaOrganizer.Infrastructure.Persistence.Repositories;

/// <summary>
/// CONCEPTO: implementación GENÉRICA del patrón Repository.
/// QUÉ: una sola clase implementa el CRUD para CUALQUIER entidad gracias al
/// parámetro de tipo T; los repositorios concretos heredan de aquí y solo
/// agregan sus consultas específicas (Open/Closed: abierta a extensión,
/// cerrada a modificación).
/// Nótese que Update/Remove NO llaman SaveChanges: confirmar la transacción
/// es responsabilidad del Unit of Work.
/// </summary>
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly AppDbContext Context;

    public Repository(AppDbContext context)
    {
        Context = context;
    }

    public async Task<T?> GetByIdAsync(int id) => await Context.Set<T>().FindAsync(id);

    public async Task<List<T>> GetAllAsync() => await Context.Set<T>().ToListAsync();

    public async Task AddAsync(T entity) => await Context.Set<T>().AddAsync(entity);

    public void Update(T entity) => Context.Set<T>().Update(entity);

    public void Remove(T entity) => Context.Set<T>().Remove(entity);
}
