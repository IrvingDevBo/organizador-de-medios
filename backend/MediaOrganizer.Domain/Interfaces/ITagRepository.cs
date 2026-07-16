using MediaOrganizer.Domain.Entities;

namespace MediaOrganizer.Domain.Interfaces;

public interface ITagRepository : IRepository<Tag>
{
    /// <summary>Busca una etiqueta por su nombre normalizado.</summary>
    Task<Tag?> GetByNameAsync(string nombreNormalizado);

    /// <summary>
    /// Todas las etiquetas en uso con su conteo de items (RF-F07/RF-B08:
    /// panel de etiquetas más usadas). Devuelve (etiqueta, conteo).
    /// </summary>
    Task<List<(Tag Tag, int Count)>> ListWithCountAsync();
}
