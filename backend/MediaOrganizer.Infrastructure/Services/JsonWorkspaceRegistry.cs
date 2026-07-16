using System.Text.Json;
using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// v1.5 — Implementación del registro de espacios sobre un archivo
/// espacios.json (PRD espacios, RF-E01/E02).
///
/// CONCEPTO: estado de APLICACIÓN vs estado de NEGOCIO. La lista de
/// espacios no puede vivir en la BD — ¡es la que decide QUÉ BD usar! —
/// así que vive en un JSON junto a la app. Todo acceso pasa por un lock:
/// este singleton lo leen todas las peticiones (cada DbContext le pide la
/// conexión) y lo escriben las operaciones de espacios.
///
/// RF-E02 (compatibilidad): si el archivo no existe, se crea con un único
/// espacio "Personal" apuntando a la BD de appsettings.json — la app
/// recién actualizada arranca exactamente igual que antes.
/// </summary>
public class JsonWorkspaceRegistry : IWorkspaceRegistry
{
    private sealed record Model(string Active, List<WorkspaceInfo> Workspaces);

    private readonly WorkspacesSettings _settings;
    private readonly object _lock = new();
    private Model _model;

    public JsonWorkspaceRegistry(IOptions<WorkspacesSettings> settings)
    {
        _settings = settings.Value;
        _model = LoadOrSeed();
    }

    public string ActiveName
    {
        get { lock (_lock) return _model.Active; }
    }

    public string CurrentConnectionString
    {
        get
        {
            lock (_lock)
            {
                var workspace = _model.Workspaces.First(e => e.Name == _model.Active);
                // Ruta absoluta: las relativas del registro se resuelven
                // contra la carpeta del propio registro (el content root).
                var baseDir = Path.GetDirectoryName(_settings.RegistryPath)!;
                var path = Path.IsPathRooted(workspace.File)
                    ? workspace.File
                    : Path.GetFullPath(Path.Combine(baseDir, workspace.File));
                return $"Data Source={path}";
            }
        }
    }

    public IReadOnlyList<WorkspaceInfo> List()
    {
        lock (_lock) return _model.Workspaces.ToList();
    }

    public void Activate(string name)
    {
        lock (_lock)
        {
            var workspace = Find(name);
            _model = _model with { Active = workspace.Name };
            Save();
        }
    }

    public WorkspaceInfo Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 40)
            throw new ConflictException("El nombre del espacio es obligatorio (máximo 40 caracteres).");

        lock (_lock)
        {
            if (_model.Workspaces.Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictException($"Ya existe un espacio llamado \"{name}\".");

            // Derivar el archivo del nombre: "Trabajo 2026" → espacios/trabajo-2026.db
            var slug = new string(name.ToLowerInvariant()
                    .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray())
                .Trim('-');
            if (slug.Length == 0) slug = "workspace";

            var baseDir = Path.GetDirectoryName(_settings.RegistryPath)!;
            Directory.CreateDirectory(Path.Combine(baseDir, RelativeDbFolder()));

            // Evitar colisión de archivo si dos nombres generan el mismo slug
            var file = Path.Combine(RelativeDbFolder(), $"{slug}.db");
            var counter = 2;
            while (_model.Workspaces.Any(e => string.Equals(e.File, file, StringComparison.OrdinalIgnoreCase)))
            {
                file = Path.Combine(RelativeDbFolder(), $"{slug}-{counter}.db");
                counter++;
            }

            var workspace = new WorkspaceInfo(name, file);
            _model.Workspaces.Add(workspace);
            Save();
            return workspace;
        }
    }

    public void Rename(string name, string newName)
    {
        if (string.IsNullOrWhiteSpace(newName) || newName.Length > 40)
            throw new ConflictException("El nombre nuevo es obligatorio (máximo 40 caracteres).");

        lock (_lock)
        {
            var workspace = Find(name);
            if (_model.Workspaces.Any(e => e != workspace &&
                string.Equals(e.Name, newName, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictException($"Ya existe un espacio llamado \"{newName}\".");

            var index = _model.Workspaces.IndexOf(workspace);
            _model.Workspaces[index] = workspace with { Name = newName };
            if (_model.Active == workspace.Name)
                _model = _model with { Active = newName };
            Save();
        }
    }

    public void Remove(string name)
    {
        lock (_lock)
        {
            var workspace = Find(name);
            if (workspace.Name == _model.Active)
                throw new ConflictException(
                    "No puedes quitar el espacio activo: cambia a otro espacio primero.");

            // RF-E11: SOLO se quita de la lista; el .db queda intacto en disco
            _model.Workspaces.Remove(workspace);
            Save();
        }
    }

    // ─────────────────────── privados ───────────────────────

    private WorkspaceInfo Find(string name) =>
        _model.Workspaces.FirstOrDefault(e =>
            string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new NotFoundException($"No existe el espacio \"{name}\".");

    private string RelativeDbFolder() =>
        Path.IsPathRooted(_settings.DbFolder)
            ? _settings.DbFolder
            : Path.GetFileName(_settings.DbFolder.TrimEnd(Path.DirectorySeparatorChar));

    private Model LoadOrSeed()
    {
        if (File.Exists(_settings.RegistryPath))
        {
            var json = File.ReadAllText(_settings.RegistryPath);
            var model = JsonSerializer.Deserialize<Model>(json, JsonOptions);
            if (model is { Workspaces.Count: > 0 } &&
                model.Workspaces.Any(e => e.Name == model.Active))
                return model;
        }

        // RF-E02: sembrar desde appsettings — "Data Source=organizador.db"
        var seedFile = _settings.SeedConnection
            .Split('=', 2).ElementAtOrDefault(1)?.Trim() ?? "organizador.db";
        var seed = new Model("Personal", [new WorkspaceInfo("Personal", seedFile)]);
        _model = seed;
        Save();
        return seed;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private void Save() =>
        File.WriteAllText(_settings.RegistryPath, JsonSerializer.Serialize(_model, JsonOptions));
}
