namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// v1.5 — Puerto para aplicar las migraciones de EF Core a la BD del
/// espacio ACTIVO. Application orquesta el cambio de espacio pero no conoce
/// el AppDbContext (es de Infrastructure); este contrato le da el "migra la
/// BD actual" sin romper la dirección de dependencias.
/// </summary>
public interface IDbMigrator
{
    Task MigrateActiveDbAsync();
}
