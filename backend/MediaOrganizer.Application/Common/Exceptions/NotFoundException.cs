namespace MediaOrganizer.Application.Common.Exceptions;

/// <summary>
/// CONCEPTO: Excepciones de aplicación personalizadas.
/// QUÉ: excepciones semánticas que las capas superiores pueden mapear a
/// códigos HTTP (esta → 404) en el middleware global de excepciones.
/// POR QUÉ: los servicios lanzan errores de negocio SIN saber de HTTP;
/// la traducción a status codes ocurre en un solo lugar (ver
/// ExceptionHandlingMiddleware en la capa API). Separation of concerns.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}
