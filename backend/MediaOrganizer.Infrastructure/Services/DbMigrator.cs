using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// v1.5 — Aplica las migraciones a la BD del espacio ACTIVO. Como el
/// DbContext resuelve su conexión por petición (leyendo el registro), basta
/// crear un scope DESPUÉS de activar el espacio: el contexto de ese scope ya
/// apunta a la BD nueva, y Migrate() la crea/actualiza si hace falta.
/// </summary>
public class DbMigrator : IDbMigrator
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DbMigrator(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task MigrateActiveDbAsync()
    {
        // Al cambiar de espacio, soltar las conexiones POOLEADAS del espacio
        // anterior: SQLite mantiene los .db abiertos en el pool y eso impide,
        // por ejemplo, borrar a mano la BD de un espacio que quitaste.
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
}
