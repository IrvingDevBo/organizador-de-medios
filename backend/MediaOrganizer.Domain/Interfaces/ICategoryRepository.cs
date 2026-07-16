using MediaOrganizer.Domain.Entities;

namespace MediaOrganizer.Domain.Interfaces;

public interface ICategoryRepository : IRepository<Category>
{
    Task<Category?> GetByNameAsync(string nombre);
}
