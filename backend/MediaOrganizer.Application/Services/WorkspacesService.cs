using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Workspaces;
using MediaOrganizer.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MediaOrganizer.Application.Services;

public interface IWorkspacesService
{
    WorkspacesInfoDto List();
    Task<WorkspacesInfoDto> CrearYActivateAsync(CreateWorkspaceRequest request);
    Task<WorkspacesInfoDto> ActivateAsync(ActivateWorkspaceRequest request);
    WorkspacesInfoDto Rename(string nombre, RenameWorkspaceRequest request);
    WorkspacesInfoDto Remove(string nombre);
}

/// <summary>
/// v1.5 — Orquestador del cambio de espacio (PRD espacios de trabajo).
/// Coordina las tres piezas del cambio:
///  1. RF-E08: verificar que no haya operaciones largas en curso (una
///     descarga escribiría en la BD equivocada tras el cambio);
///  2. actualizar el registro (espacios.json);
///  3. preparar la BD destino: migraciones + backfill idempotente — lo
///     mismo que hace el arranque de la app, porque activar un espacio ES
///     un "arranque" de esa biblioteca.
/// Singleton sin estado propio (el estado vive en el registro).
/// </summary>
public class WorkspacesService : IWorkspacesService
{
    private readonly IWorkspaceRegistry _registro;
    private readonly IDbMigrator _migrador;
    private readonly IDownloadService _descargas;
    private readonly IDatesUpdateService _fechas;
    private readonly IServiceScopeFactory _scopeFactory;

    public WorkspacesService(
        IWorkspaceRegistry registro,
        IDbMigrator migrador,
        IDownloadService descargas,
        IDatesUpdateService fechas,
        IServiceScopeFactory scopeFactory)
    {
        _registro = registro;
        _migrador = migrador;
        _descargas = descargas;
        _fechas = fechas;
        _scopeFactory = scopeFactory;
    }

    public WorkspacesInfoDto List() => ADto();

    public async Task<WorkspacesInfoDto> CrearYActivateAsync(CreateWorkspaceRequest request)
    {
        VerifyNoOperationsInProgress();
        var espacio = _registro.Crear(request.Name.Trim());
        return await ActivateInternalAsync(espacio.Name);
    }

    public async Task<WorkspacesInfoDto> ActivateAsync(ActivateWorkspaceRequest request)
    {
        var nombre = request.Name.Trim();
        if (string.Equals(nombre, _registro.ActiveName, StringComparison.OrdinalIgnoreCase))
            return ADto(); // ya es el activo: nada que hacer

        VerifyNoOperationsInProgress();
        return await ActivateInternalAsync(nombre);
    }

    public WorkspacesInfoDto Rename(string nombre, RenameWorkspaceRequest request)
    {
        _registro.Rename(nombre.Trim(), request.NuevoName.Trim());
        return ADto();
    }

    public WorkspacesInfoDto Remove(string nombre)
    {
        _registro.Remove(nombre.Trim());
        return ADto();
    }

    private async Task<WorkspacesInfoDto> ActivateInternalAsync(string nombre)
    {
        _registro.Activate(nombre);

        // Preparar la BD destino como en el arranque: crear/migrar y
        // completar datos derivados. Ambas operaciones son idempotentes.
        await _migrador.MigrateActiveDbAsync();
        using (var scope = _scopeFactory.CreateScope())
        {
            var links = scope.ServiceProvider.GetRequiredService<ILinkService>();
            await links.BackfillNormalizedUrlsAsync();
        }

        return ADto();
    }

    /// <summary>RF-E08: cambiar de BD con una descarga o lote en curso escribiría en la biblioteca equivocada.</summary>
    private void VerifyNoOperationsInProgress()
    {
        if (_descargas.Status is { Fase: "descargando" or "guardando" })
            throw new ConflictException(
                "Hay una descarga en curso. Espera a que termine (o cancélala) antes de cambiar de espacio.");
        if (_fechas.Status is { Fase: "procesando" })
            throw new ConflictException(
                "Hay una actualización de fechas en curso. Espera o cancélala antes de cambiar de espacio.");
    }

    private WorkspacesInfoDto ADto()
    {
        var activo = _registro.ActiveName;
        return new WorkspacesInfoDto(
            activo,
            _registro.List()
                .Select(e => new WorkspaceDto(e.Name, e.File, e.Name == activo))
                .ToList());
    }
}
