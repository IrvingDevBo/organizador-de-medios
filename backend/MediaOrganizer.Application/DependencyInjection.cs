using FluentValidation;
using MediaOrganizer.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MediaOrganizer.Application;

/// <summary>
/// CONCEPTO: registro de INYECCIÓN DE DEPENDENCIAS por capa.
/// QUÉ: método de extensión que registra en el contenedor nativo de .NET
/// todos los servicios de esta capa. Program.cs solo llama AddApplication().
/// POR QUÉ: cada capa sabe registrar lo suyo (cohesión); el host no necesita
/// conocer las clases internas de Application.
/// Ciclo de vida "Scoped": una instancia por request HTTP — el adecuado
/// cuando se comparte un DbContext, que también es Scoped.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IConfiguracionService, ConfiguracionService>();
        services.AddScoped<ICategoriaService, CategoriaService>();
        services.AddScoped<IInboxService, InboxService>();
        services.AddScoped<IMediaItemService, MediaItemService>();
        services.AddScoped<ILinkService, LinkService>();
        services.AddScoped<IBibliotecaService, BibliotecaService>();
        services.AddScoped<IEtiquetaService, EtiquetaService>(); // v1.1

        // v1.2: SINGLETON a propósito — guarda el estado de la única
        // descarga en curso (PRD 4.5: una a la vez); ver DescargaService.
        services.AddSingleton<IDescargaService, DescargaService>();

        // v1.3: lote de fechas, también singleton con estado (una a la vez)
        services.AddSingleton<IActualizacionFechasService, ActualizacionFechasService>();

        services.AddScoped<IPapeleraService, PapeleraService>(); // v1.4

        // v1.5: orquestador de espacios de trabajo (singleton: coordina
        // registro + migraciones + bloqueo por operaciones en curso)
        services.AddSingleton<IEspaciosService, EspaciosService>();

        // Registra TODOS los validadores de FluentValidation del ensamblado
        // de una vez (los encuentra por reflexión).
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
