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
    private sealed record Modelo(string Active, List<WorkspaceInfo> Workspaces);

    private readonly WorkspacesSettings _settings;
    private readonly object _lock = new();
    private Modelo _modelo;

    public JsonWorkspaceRegistry(IOptions<WorkspacesSettings> settings)
    {
        _settings = settings.Value;
        _modelo = CargarOSembrar();
    }

    public string ActiveName
    {
        get { lock (_lock) return _modelo.Active; }
    }

    public string CurrentConnectionString
    {
        get
        {
            lock (_lock)
            {
                var espacio = _modelo.Workspaces.First(e => e.Name == _modelo.Active);
                // Ruta absoluta: las relativas del registro se resuelven
                // contra la carpeta del propio registro (el content root).
                var baseDir = Path.GetDirectoryName(_settings.RegistryPath)!;
                var ruta = Path.IsPathRooted(espacio.File)
                    ? espacio.File
                    : Path.GetFullPath(Path.Combine(baseDir, espacio.File));
                return $"Data Source={ruta}";
            }
        }
    }

    public IReadOnlyList<WorkspaceInfo> List()
    {
        lock (_lock) return _modelo.Workspaces.ToList();
    }

    public void Activate(string nombre)
    {
        lock (_lock)
        {
            var espacio = Buscar(nombre);
            _modelo = _modelo with { Active = espacio.Name };
            Guardar();
        }
    }

    public WorkspaceInfo Crear(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 40)
            throw new ConflictException("El nombre del espacio es obligatorio (máximo 40 caracteres).");

        lock (_lock)
        {
            if (_modelo.Workspaces.Any(e => string.Equals(e.Name, nombre, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictException($"Ya existe un espacio llamado \"{nombre}\".");

            // Derivar el archivo del nombre: "Trabajo 2026" → espacios/trabajo-2026.db
            var slug = new string(nombre.ToLowerInvariant()
                    .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray())
                .Trim('-');
            if (slug.Length == 0) slug = "espacio";

            var baseDir = Path.GetDirectoryName(_settings.RegistryPath)!;
            Directory.CreateDirectory(Path.Combine(baseDir, RelativoDbFolder()));

            // Evitar colisión de archivo si dos nombres generan el mismo slug
            var archivo = Path.Combine(RelativoDbFolder(), $"{slug}.db");
            var contador = 2;
            while (_modelo.Workspaces.Any(e => string.Equals(e.File, archivo, StringComparison.OrdinalIgnoreCase)))
            {
                archivo = Path.Combine(RelativoDbFolder(), $"{slug}-{contador}.db");
                contador++;
            }

            var espacio = new WorkspaceInfo(nombre, archivo);
            _modelo.Workspaces.Add(espacio);
            Guardar();
            return espacio;
        }
    }

    public void Rename(string nombre, string nuevoName)
    {
        if (string.IsNullOrWhiteSpace(nuevoName) || nuevoName.Length > 40)
            throw new ConflictException("El nombre nuevo es obligatorio (máximo 40 caracteres).");

        lock (_lock)
        {
            var espacio = Buscar(nombre);
            if (_modelo.Workspaces.Any(e => e != espacio &&
                string.Equals(e.Name, nuevoName, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictException($"Ya existe un espacio llamado \"{nuevoName}\".");

            var indice = _modelo.Workspaces.IndexOf(espacio);
            _modelo.Workspaces[indice] = espacio with { Name = nuevoName };
            if (_modelo.Active == espacio.Name)
                _modelo = _modelo with { Active = nuevoName };
            Guardar();
        }
    }

    public void Remove(string nombre)
    {
        lock (_lock)
        {
            var espacio = Buscar(nombre);
            if (espacio.Name == _modelo.Active)
                throw new ConflictException(
                    "No puedes quitar el espacio activo: cambia a otro espacio primero.");

            // RF-E11: SOLO se quita de la lista; el .db queda intacto en disco
            _modelo.Workspaces.Remove(espacio);
            Guardar();
        }
    }

    // ─────────────────────── privados ───────────────────────

    private WorkspaceInfo Buscar(string nombre) =>
        _modelo.Workspaces.FirstOrDefault(e =>
            string.Equals(e.Name, nombre, StringComparison.OrdinalIgnoreCase))
        ?? throw new NotFoundException($"No existe el espacio \"{nombre}\".");

    private string RelativoDbFolder() =>
        Path.IsPathRooted(_settings.DbFolder)
            ? _settings.DbFolder
            : Path.GetFileName(_settings.DbFolder.TrimEnd(Path.DirectorySeparatorChar));

    private Modelo CargarOSembrar()
    {
        if (File.Exists(_settings.RegistryPath))
        {
            var json = File.ReadAllText(_settings.RegistryPath);
            var modelo = JsonSerializer.Deserialize<Modelo>(json, OpcionesJson);
            if (modelo is { Workspaces.Count: > 0 } &&
                modelo.Workspaces.Any(e => e.Name == modelo.Active))
                return modelo;
        }

        // RF-E02: sembrar desde appsettings — "Data Source=organizador.db"
        var archivoSeed = _settings.SeedConnection
            .Split('=', 2).ElementAtOrDefault(1)?.Trim() ?? "organizador.db";
        var seed = new Modelo("Personal", [new WorkspaceInfo("Personal", archivoSeed)]);
        _modelo = seed;
        Guardar();
        return seed;
    }

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private void Guardar() =>
        File.WriteAllText(_settings.RegistryPath, JsonSerializer.Serialize(_modelo, OpcionesJson));
}
