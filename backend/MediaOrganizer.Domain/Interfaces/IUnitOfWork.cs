namespace MediaOrganizer.Domain.Interfaces;

/// <summary>
/// CONCEPTO: Patrón Unit of Work.
/// QUÉ: agrupa los repositorios y expone un único punto de confirmación
/// (SaveChangesAsync) para que varias operaciones se persistan juntas.
/// POR QUÉ: al clasificar un archivo se actualiza el item y quizá se toca
/// más de una entidad; queremos UNA transacción, no un SaveChanges por
/// repositorio. También simplifica la inyección: los servicios reciben un
/// solo IUnitOfWork en lugar de N repositorios.
/// </summary>
public interface IUnitOfWork
{
    IMediaItemRepository Items { get; }
    ICategoriaRepository Categorias { get; }
    IUsuarioRepository Usuarios { get; }
    IConfiguracionRepository Configuracion { get; }
    IEtiquetaRepository Etiquetas { get; } // v1.1: etiquetas de las descripciones

    /// <summary>Confirma todos los cambios pendientes en una sola transacción.</summary>
    Task<int> SaveChangesAsync();
}
