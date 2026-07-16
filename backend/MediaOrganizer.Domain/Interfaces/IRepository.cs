namespace MediaOrganizer.Domain.Interfaces;

/// <summary>
/// CONCEPTO: Patrón Repository + GENERICS.
/// QUÉ: abstrae el acceso a datos detrás de una interfaz; el parámetro de
/// tipo T ("generic") permite escribir UNA sola vez las operaciones CRUD
/// comunes y reutilizarlas para cualquier entidad (DRY).
/// POR QUÉ: los servicios de Application dependen de esta interfaz y no de
/// EF Core (Inversión de Dependencias, la "D" de SOLID). Si mañana se cambia
/// SQLite por otra BD, las capas superiores no se tocan.
/// La restricción "where T : class" limita T a tipos referencia (entidades).
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
