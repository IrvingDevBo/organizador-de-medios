using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Settings;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface ISettingsService
{
    Task<SettingsDto> GetAsync();
    Task<SettingsDto> SaveAsync(SaveSettingsRequest request);

    /// <summary>Devuelve la configuración o lanza error si aún no se definió (uso interno de otros servicios).</summary>
    Task<Settings> GetRequiredAsync();

    /// <summary>
    /// v1.4: ruta EFECTIVA de la carpeta "Para eliminar" (la configurada o el
    /// default {organized}\_Para eliminar). Un solo lugar calcula el default.
    /// </summary>
    string EffectiveToDeletePath(Settings config);
}

/// <summary>
/// RF-01: configurar rutas desde la UI, persistidas en la BD como fila única.
/// Si las carpetas no existen se crean, para que el primer arranque sea fluido.
/// v1.4: + carpeta "Para eliminar" (RF-DEL02) y validación de que el
/// organizado no esté dentro del inbox (el escaneo recursivo lo re-leería).
/// </summary>
public class SettingsService : ISettingsService
{
    private const string DefaultToDeleteFolder = "_Para eliminar";

    /// <summary>v1.5 (RF-E09): nombre del archivo-marcador que declara qué espacio usa una carpeta.</summary>
    public const string MarkerFile = ".organizador-espacio";

    private readonly IUnitOfWork _uow;
    private readonly IFileSystemService _fs;
    private readonly IWorkspaceRegistry _workspaces;

    public SettingsService(IUnitOfWork uow, IFileSystemService fs, IWorkspaceRegistry workspaces)
    {
        _uow = uow;
        _fs = fs;
        _workspaces = workspaces;
    }

    public string EffectiveToDeletePath(Settings config) =>
        string.IsNullOrWhiteSpace(config.ToDeletePath)
            ? Path.Combine(config.OrganizedPath, DefaultToDeleteFolder)
            : config.ToDeletePath;

    public async Task<SettingsDto> GetAsync()
    {
        var config = await _uow.Settings.GetAsync();
        return config is null
            ? new SettingsDto(string.Empty, string.Empty, false, string.Empty)
            : new SettingsDto(config.InboxPath, config.OrganizedPath, true,
                EffectiveToDeletePath(config));
    }

    public async Task<SettingsDto> SaveAsync(SaveSettingsRequest request)
    {
        var inbox = Path.GetFullPath(request.InboxPath.Trim());
        var organized = Path.GetFullPath(request.OrganizedPath.Trim());
        var toDelete = string.IsNullOrWhiteSpace(request.ToDeletePath)
            ? null
            : Path.GetFullPath(request.ToDeletePath.Trim());

        // v1.4 (RF-REC05): con escaneo recursivo, el organizado dentro del
        // inbox haría que la app re-escanee lo ya clasificado. Se bloquea.
        if (IsInside(organized, inbox))
            throw new ConflictException(
                "La carpeta organizada no puede estar dentro del inbox: el escaneo recursivo la volvería a leer.");

        // v1.5 (RF-E09): ¿alguna de estas carpetas pertenece a OTRO espacio?
        // Se advierte (409) nombrando al dueño y sugiriendo una alternativa;
        // el usuario puede continuar reenviando con la confirmación puesta.
        if (!request.ConfirmFoldersFromOtherWorkspace)
        {
            foreach (var (path, kind) in new[] { (inbox, "inbox"), (organized, "organizada") })
            {
                var owner = _fs.ReadTextIfExists(Path.Combine(path, MarkerFile));
                if (owner is not null && !string.Equals(owner, _workspaces.ActiveName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(
                        $"La carpeta {kind} \"{path}\" ya la está usando el espacio \"{owner}\". " +
                        $"Si ambos espacios comparten carpetas, uno moverá archivos que el otro cree tener. " +
                        $"Sugerencia: crea una carpeta propia para \"{_workspaces.ActiveName}\" " +
                        $"(por ejemplo {path}-{_workspaces.ActiveName}). " +
                        $"Puedes continuar de todos modos confirmándolo en la pantalla de Configuración.");
                }
            }
        }

        // Crear las carpetas si no existen: primer arranque sin fricción
        if (!_fs.DirectoryExists(inbox)) _fs.CreateDirectory(inbox);
        if (!_fs.DirectoryExists(organized)) _fs.CreateDirectory(organized);

        var config = await _uow.Settings.GetAsync();
        if (config is null)
        {
            config = new Settings { InboxPath = inbox, OrganizedPath = organized, ToDeletePath = toDelete };
            await _uow.Settings.AddAsync(config);
        }
        else
        {
            config.InboxPath = inbox;
            config.OrganizedPath = organized;
            config.ToDeletePath = toDelete;
            _uow.Settings.Update(config);
        }

        await _uow.SaveChangesAsync();

        // v1.5 (RF-E09): dejar constancia de qué espacio usa estas carpetas.
        // Mejor esfuerzo: si no se puede escribir, no rompe el guardado.
        foreach (var path in new[] { inbox, organized })
        {
            try { _fs.WriteText(Path.Combine(path, MarkerFile), _workspaces.ActiveName); }
            catch { /* marcador es una salvaguarda, no un requisito duro */ }
        }

        return new SettingsDto(config.InboxPath, config.OrganizedPath, true,
            EffectiveToDeletePath(config));
    }

    public async Task<Settings> GetRequiredAsync()
    {
        var config = await _uow.Settings.GetAsync();
        if (config is null)
            throw new ConflictException(
                "Aún no configuraste las rutas de inbox y carpeta organizada. Ve a Configuración.");
        return config;
    }

    /// <summary>¿La ruta es igual al posible padre, o está dentro de él?</summary>
    internal static bool IsInside(string path, string possibleParent)
    {
        var r = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
        var p = Path.GetFullPath(possibleParent).TrimEnd(Path.DirectorySeparatorChar);
        return string.Equals(r, p, StringComparison.OrdinalIgnoreCase) ||
               r.StartsWith(p + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
