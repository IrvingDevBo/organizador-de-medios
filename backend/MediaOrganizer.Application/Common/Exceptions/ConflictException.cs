namespace MediaOrganizer.Application.Common.Exceptions;

/// <summary>
/// Regla de negocio violada (se mapea a HTTP 409 en el middleware):
/// categoría duplicada, categoría con contenido que no se puede eliminar,
/// archivo bloqueado/faltante, rutas sin configurar, etc.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
