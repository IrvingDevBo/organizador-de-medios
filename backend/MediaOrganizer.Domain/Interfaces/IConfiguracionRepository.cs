using MediaOrganizer.Domain.Entities;

namespace MediaOrganizer.Domain.Interfaces;

public interface IConfiguracionRepository : IRepository<Configuracion>
{
    /// <summary>Devuelve la única fila de configuración, o null si aún no se configuró.</summary>
    Task<Configuracion?> GetAsync();
}
