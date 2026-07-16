using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Interfaces;
using MediaOrganizer.Infrastructure.Persistence;
using MediaOrganizer.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediaOrganizer.Infrastructure;

/// <summary>
/// Registro de DI de la capa Infrastructure: aquí se "atan" las interfaces
/// (definidas en Domain/Application) con sus implementaciones concretas.
/// Este es el corazón práctico de la Inversión de Dependencias: ninguna
/// otra capa sabe qué clase concreta está detrás de cada interfaz.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // v1.5 — CONEXIÓN DINÁMICA (PRD espacios de trabajo, RF-E04).
        // Antes la cadena de conexión se fijaba UNA vez al arrancar; ahora la
        // sobrecarga de AddDbContext que recibe el IServiceProvider la
        // resuelve EN CADA PETICIÓN preguntándole al registro de espacios.
        // Como el DbContext es Scoped (uno por request), activar otro espacio
        // hace que las peticiones siguientes ya abran la BD nueva — cambio de
        // biblioteca en caliente, sin reiniciar el backend.
        services.AddDbContext<AppDbContext>((sp, options) =>
            options.UseSqlite(sp.GetRequiredService<IWorkspaceRegistry>().CurrentConnectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Singleton: servicios SIN estado; una sola instancia para toda la app.
        services.AddSingleton<IFileSystemService, FileSystemService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IVideoDownloader, YtDlpDownloader>(); // v1.2: motor yt-dlp
        services.AddSingleton<IMetadataExtractor, MetadataExtractor>(); // v1.3: fecha de publicación

        // v1.5: registro de espacios (espacios.json) + migrador del activo
        services.AddSingleton<IWorkspaceRegistry, JsonWorkspaceRegistry>();
        services.AddSingleton<IDbMigrator, DbMigrator>();

        return services;
    }
}
