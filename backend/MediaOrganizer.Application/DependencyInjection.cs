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
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IInboxService, InboxService>();
        services.AddScoped<IMediaItemService, MediaItemService>();
        services.AddScoped<ILinkService, LinkService>();
        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<ITagService, TagService>(); // v1.1

        // v1.2: SINGLETON a propósito — guarda el estado de la única
        // descarga en curso (PRD 4.5: una a la vez); ver DownloadService.
        services.AddSingleton<IDownloadService, DownloadService>();

        // v1.3: lote de fechas, también singleton con estado (una a la vez)
        services.AddSingleton<IDatesUpdateService, DatesUpdateService>();

        services.AddScoped<ITrashService, TrashService>(); // v1.4

        // v1.11: preview de links. Scoped (lee un item por request); el caché
        // que hay detrás es Singleton y sobrevive a la petición.
        services.AddScoped<ILinkPreviewService, LinkPreviewService>();

        // v1.5: orquestador de espacios de trabajo (singleton: coordina
        // registro + migraciones + bloqueo por operaciones en curso)
        services.AddSingleton<IWorkspacesService, WorkspacesService>();

        // Registra TODOS los validadores de FluentValidation del ensamblado
        // de una vez (los encuentra por reflexión).
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
