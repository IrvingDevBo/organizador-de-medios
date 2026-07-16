using MediaOrganizer.Domain.Entities;

namespace MediaOrganizer.Domain.Interfaces;

public interface IUsuarioRepository : IRepository<Usuario>
{
    Task<Usuario?> GetByEmailAsync(string email);
}
