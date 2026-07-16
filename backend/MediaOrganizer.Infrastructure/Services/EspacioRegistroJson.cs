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
public class EspacioRegistroJson : IEspacioRegistro
{
    private sealed record Modelo(string Activo, List<EspacioInfo> Espacios);

    private readonly EspaciosSettings _settings;
    private readonly object _lock = new();
    private Modelo _modelo;

    public EspacioRegistroJson(IOptions<EspaciosSettings> settings)
    {
        _settings = settings.Value;
        _modelo = CargarOSembrar();
    }

    public string NombreActivo
    {
        get { lock (_lock) return _modelo.Activo; }
    }

    public string ConnectionStringActual
    {
        get
        {
            lock (_lock)
            {
                var espacio = _modelo.Espacios.First(e => e.Nombre == _modelo.Activo);
                // Ruta absoluta: las relativas del registro se resuelven
                // contra la carpeta del propio registro (el content root).
                var baseDir = Path.GetDirectoryName(_settings.RutaRegistro)!;
                var ruta = Path.IsPathRooted(espacio.Archivo)
                    ? espacio.Archivo
                    : Path.GetFullPath(Path.Combine(baseDir, espacio.Archivo));
                return $"Data Source={ruta}";
            }
        }
    }

    public IReadOnlyList<EspacioInfo> Listar()
    {
        lock (_lock) return _modelo.Espacios.ToList();
    }

    public void Activar(string nombre)
    {
        lock (_lock)
        {
            var espacio = Buscar(nombre);
            _modelo = _modelo with { Activo = espacio.Nombre };
            Guardar();
        }
    }

    public EspacioInfo Crear(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 40)
            throw new ConflictException("El nombre del espacio es obligatorio (máximo 40 caracteres).");

        lock (_lock)
        {
            if (_modelo.Espacios.Any(e => string.Equals(e.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictException($"Ya existe un espacio llamado \"{nombre}\".");

            // Derivar el archivo del nombre: "Trabajo 2026" → espacios/trabajo-2026.db
            var slug = new string(nombre.ToLowerInvariant()
                    .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray())
                .Trim('-');
            if (slug.Length == 0) slug = "espacio";

            var baseDir = Path.GetDirectoryName(_settings.RutaRegistro)!;
            Directory.CreateDirectory(Path.Combine(baseDir, RelativoCarpetaBds()));

            // Evitar colisión de archivo si dos nombres generan el mismo slug
            var archivo = Path.Combine(RelativoCarpetaBds(), $"{slug}.db");
            var contador = 2;
            while (_modelo.Espacios.Any(e => string.Equals(e.Archivo, archivo, StringComparison.OrdinalIgnoreCase)))
            {
                archivo = Path.Combine(RelativoCarpetaBds(), $"{slug}-{contador}.db");
                contador++;
            }

            var espacio = new EspacioInfo(nombre, archivo);
            _modelo.Espacios.Add(espacio);
            Guardar();
            return espacio;
        }
    }

    public void Renombrar(string nombre, string nuevoNombre)
    {
        if (string.IsNullOrWhiteSpace(nuevoNombre) || nuevoNombre.Length > 40)
            throw new ConflictException("El nombre nuevo es obligatorio (máximo 40 caracteres).");

        lock (_lock)
        {
            var espacio = Buscar(nombre);
            if (_modelo.Espacios.Any(e => e != espacio &&
                string.Equals(e.Nombre, nuevoNombre, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictException($"Ya existe un espacio llamado \"{nuevoNombre}\".");

            var indice = _modelo.Espacios.IndexOf(espacio);
            _modelo.Espacios[indice] = espacio with { Nombre = nuevoNombre };
            if (_modelo.Activo == espacio.Nombre)
                _modelo = _modelo with { Activo = nuevoNombre };
            Guardar();
        }
    }

    public void Quitar(string nombre)
    {
        lock (_lock)
        {
            var espacio = Buscar(nombre);
            if (espacio.Nombre == _modelo.Activo)
                throw new ConflictException(
                    "No puedes quitar el espacio activo: cambia a otro espacio primero.");

            // RF-E11: SOLO se quita de la lista; el .db queda intacto en disco
            _modelo.Espacios.Remove(espacio);
            Guardar();
        }
    }

    // ─────────────────────── privados ───────────────────────

    private EspacioInfo Buscar(string nombre) =>
        _modelo.Espacios.FirstOrDefault(e =>
            string.Equals(e.Nombre, nombre, StringComparison.OrdinalIgnoreCase))
        ?? throw new NotFoundException($"No existe el espacio \"{nombre}\".");

    private string RelativoCarpetaBds() =>
        Path.IsPathRooted(_settings.CarpetaBds)
            ? _settings.CarpetaBds
            : Path.GetFileName(_settings.CarpetaBds.TrimEnd(Path.DirectorySeparatorChar));

    private Modelo CargarOSembrar()
    {
        if (File.Exists(_settings.RutaRegistro))
        {
            var json = File.ReadAllText(_settings.RutaRegistro);
            var modelo = JsonSerializer.Deserialize<Modelo>(json, OpcionesJson);
            if (modelo is { Espacios.Count: > 0 } &&
                modelo.Espacios.Any(e => e.Nombre == modelo.Activo))
                return modelo;
        }

        // RF-E02: sembrar desde appsettings — "Data Source=organizador.db"
        var archivoSeed = _settings.ConexionSeed
            .Split('=', 2).ElementAtOrDefault(1)?.Trim() ?? "organizador.db";
        var seed = new Modelo("Personal", [new EspacioInfo("Personal", archivoSeed)]);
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
        File.WriteAllText(_settings.RutaRegistro, JsonSerializer.Serialize(_modelo, OpcionesJson));
}
