using System.Text.Json;
using MediaOrganizer.Application.Common.Exceptions;

namespace MediaOrganizer.API.Middleware;

/// <summary>
/// CONCEPTO: MIDDLEWARE de ASP.NET Core + manejo GLOBAL de excepciones.
/// QUÉ: un middleware es un eslabón del pipeline HTTP: recibe el request,
/// puede hacer algo antes/después, y llama al siguiente eslabón (next).
/// Este envuelve TODO el pipeline en un try/catch: cualquier excepción de
/// cualquier controlador/servicio termina aquí.
/// POR QUÉ: los controladores no necesitan try/catch repetidos (DRY); las
/// excepciones semánticas de Application se traducen a códigos HTTP en un
/// único lugar, y los errores inesperados devuelven un 500 controlado sin
/// filtrar detalles internos.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context); // continuar con el resto del pipeline
        }
        catch (NotFoundException ex)
        {
            await EscribirError(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (ConflictException ex)
        {
            await EscribirError(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            // Ej.: la app no tiene permisos de Windows sobre una carpeta
            await EscribirError(context, StatusCodes.Status403Forbidden,
                $"Sin permisos del sistema de archivos: {ex.Message}");
        }
        catch (Exception ex)
        {
            // Error no previsto: se loguea completo pero al cliente solo va
            // un mensaje genérico (no exponer stack traces es buena práctica).
            _logger.LogError(ex, "Error no controlado en {Ruta}", context.Request.Path);
            await EscribirError(context, StatusCodes.Status500InternalServerError,
                "Ocurrió un error inesperado en el servidor.");
        }
    }

    private static Task EscribirError(HttpContext context, int statusCode, string mensaje)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        var json = JsonSerializer.Serialize(new { error = mensaje });
        return context.Response.WriteAsync(json);
    }
}
