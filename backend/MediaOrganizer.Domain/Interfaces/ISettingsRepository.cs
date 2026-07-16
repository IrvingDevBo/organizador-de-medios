using MediaOrganizer.Domain.Entities;

namespace MediaOrganizer.Domain.Interfaces;

public interface ISettingsRepository : IRepository<Settings>
{
    /// <summary>Devuelve la única fila de configuración, o null si aún no se configuró.</summary>
    Task<Settings?> GetAsync();
}
