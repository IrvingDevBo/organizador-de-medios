using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Workspaces;
using MediaOrganizer.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MediaOrganizer.Application.Services;

public interface IWorkspacesService
{
    WorkspacesInfoDto List();
    Task<WorkspacesInfoDto> CreateAndActivateAsync(CreateWorkspaceRequest request);
    Task<WorkspacesInfoDto> ActivateAsync(ActivateWorkspaceRequest request);
    WorkspacesInfoDto Rename(string name, RenameWorkspaceRequest request);
    WorkspacesInfoDto Remove(string name);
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
    private readonly IWorkspaceRegistry _registry;
    private readonly IDbMigrator _migrator;
    private readonly IDownloadService _downloads;
    private readonly IDatesUpdateService _dates;
    private readonly IServiceScopeFactory _scopeFactory;

    public WorkspacesService(
        IWorkspaceRegistry registry,
        IDbMigrator migrator,
        IDownloadService downloads,
        IDatesUpdateService dates,
        IServiceScopeFactory scopeFactory)
    {
        _registry = registry;
        _migrator = migrator;
        _downloads = downloads;
        _dates = dates;
        _scopeFactory = scopeFactory;
    }

    public WorkspacesInfoDto List() => ToDto();

    public async Task<WorkspacesInfoDto> CreateAndActivateAsync(CreateWorkspaceRequest request)
    {
        VerifyNoOperationsInProgress();
        var workspace = _registry.Create(request.Name.Trim());
        return await ActivateInternalAsync(workspace.Name);
    }

    public async Task<WorkspacesInfoDto> ActivateAsync(ActivateWorkspaceRequest request)
    {
        var name = request.Name.Trim();
        if (string.Equals(name, _registry.ActiveName, StringComparison.OrdinalIgnoreCase))
            return ToDto(); // ya es el activo: nada que hacer

        VerifyNoOperationsInProgress();
        return await ActivateInternalAsync(name);
    }

    public WorkspacesInfoDto Rename(string name, RenameWorkspaceRequest request)
    {
        _registry.Rename(name.Trim(), request.NewName.Trim());
        return ToDto();
    }

    public WorkspacesInfoDto Remove(string name)
    {
        _registry.Remove(name.Trim());
        return ToDto();
    }

    private async Task<WorkspacesInfoDto> ActivateInternalAsync(string name)
    {
        _registry.Activate(name);

        // Preparar la BD destino como en el arranque: crear/migrar y
        // completar datos derivados. Ambas operaciones son idempotentes.
        await _migrator.MigrateActiveDbAsync();
        using (var scope = _scopeFactory.CreateScope())
        {
            var links = scope.ServiceProvider.GetRequiredService<ILinkService>();
            await links.BackfillNormalizedUrlsAsync();
        }

        return ToDto();
    }

    /// <summary>RF-E08: cambiar de BD con una descarga o lote en curso escribiría en la biblioteca equivocada.</summary>
    private void VerifyNoOperationsInProgress()
    {
        if (_downloads.Status is { Phase: "downloading" or "saving" })
            throw new ConflictException(
                "Hay una descarga en curso. Espera a que termine (o cancélala) antes de cambiar de espacio.");
        if (_dates.Status is { Phase: "processing" })
            throw new ConflictException(
                "Hay una actualización de fechas en curso. Espera o cancélala antes de cambiar de espacio.");
    }

    private WorkspacesInfoDto ToDto()
    {
        var active = _registry.ActiveName;
        return new WorkspacesInfoDto(
            active,
            _registry.List()
                .Select(e => new WorkspaceDto(e.Name, e.File, e.Name == active))
                .ToList());
    }
}
