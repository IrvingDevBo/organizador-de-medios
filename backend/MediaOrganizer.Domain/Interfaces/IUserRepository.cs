using MediaOrganizer.Domain.Entities;

namespace MediaOrganizer.Domain.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
}
