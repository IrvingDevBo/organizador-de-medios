using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Configuracion;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface IConfiguracionService
{
    Task<ConfiguracionDto> ObtenerAsync();
    Task<ConfiguracionDto> GuardarAsync(GuardarConfiguracionRequest request);

    /// <summary>Devuelve la configuración o lanza error si aún no se definió (uso interno de otros servicios).</summary>
    Task<Configuracion> ObtenerRequeridaAsync();

    /// <summary>
    /// v1.4: ruta EFECTIVA de la carpeta "Para eliminar" (la configurada o el
    /// default {organizado}\_Para eliminar). Un solo lugar calcula el default.
    /// </summary>
    string RutaParaEliminarEfectiva(Configuracion config);
}

/// <summary>
/// RF-01: configurar rutas desde la UI, persistidas en la BD como fila única.
/// Si las carpetas no existen se crean, para que el primer arranque sea fluido.
/// v1.4: + carpeta "Para eliminar" (RF-DEL02) y validación de que el
/// organizado no esté dentro del inbox (el escaneo recursivo lo re-leería).
/// </summary>
public class ConfiguracionService : IConfiguracionService
{
    private const string CarpetaParaEliminarDefault = "_Para eliminar";

    /// <summary>v1.5 (RF-E09): nombre del archivo-marcador que declara qué espacio usa una carpeta.</summary>
    public const string ArchivoMarcador = ".organizador-espacio";

    private readonly IUnitOfWork _uow;
    private readonly IFileSystemService _fs;
    private readonly IEspacioRegistro _espacios;

    public ConfiguracionService(IUnitOfWork uow, IFileSystemService fs, IEspacioRegistro espacios)
    {
        _uow = uow;
        _fs = fs;
        _espacios = espacios;
    }

    public string RutaParaEliminarEfectiva(Configuracion config) =>
        string.IsNullOrWhiteSpace(config.RutaParaEliminar)
            ? Path.Combine(config.RutaOrganizado, CarpetaParaEliminarDefault)
            : config.RutaParaEliminar;

    public async Task<ConfiguracionDto> ObtenerAsync()
    {
        var config = await _uow.Configuracion.GetAsync();
        return config is null
            ? new ConfiguracionDto(string.Empty, string.Empty, false, string.Empty)
            : new ConfiguracionDto(config.RutaInbox, config.RutaOrganizado, true,
                RutaParaEliminarEfectiva(config));
    }

    public async Task<ConfiguracionDto> GuardarAsync(GuardarConfiguracionRequest request)
    {
        var inbox = Path.GetFullPath(request.RutaInbox.Trim());
        var organizado = Path.GetFullPath(request.RutaOrganizado.Trim());
        var paraEliminar = string.IsNullOrWhiteSpace(request.RutaParaEliminar)
            ? null
            : Path.GetFullPath(request.RutaParaEliminar.Trim());

        // v1.4 (RF-REC05): con escaneo recursivo, el organizado dentro del
        // inbox haría que la app re-escanee lo ya clasificado. Se bloquea.
        if (EstaDentroDe(organizado, inbox))
            throw new ConflictException(
                "La carpeta organizada no puede estar dentro del inbox: el escaneo recursivo la volvería a leer.");

        // v1.5 (RF-E09): ¿alguna de estas carpetas pertenece a OTRO espacio?
        // Se advierte (409) nombrando al dueño y sugiriendo una alternativa;
        // el usuario puede continuar reenviando con la confirmación puesta.
        if (!request.ConfirmarCarpetasDeOtroEspacio)
        {
            foreach (var (ruta, tipo) in new[] { (inbox, "inbox"), (organizado, "organizada") })
            {
                var dueno = _fs.LeerTextoSiExiste(Path.Combine(ruta, ArchivoMarcador));
                if (dueno is not null && !string.Equals(dueno, _espacios.NombreActivo, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(
                        $"La carpeta {tipo} \"{ruta}\" ya la está usando el espacio \"{dueno}\". " +
                        $"Si ambos espacios comparten carpetas, uno moverá archivos que el otro cree tener. " +
                        $"Sugerencia: crea una carpeta propia para \"{_espacios.NombreActivo}\" " +
                        $"(por ejemplo {ruta}-{_espacios.NombreActivo}). " +
                        $"Puedes continuar de todos modos confirmándolo en la pantalla de Configuración.");
                }
            }
        }

        // Crear las carpetas si no existen: primer arranque sin fricción
        if (!_fs.DirectorioExiste(inbox)) _fs.CrearDirectorio(inbox);
        if (!_fs.DirectorioExiste(organizado)) _fs.CrearDirectorio(organizado);

        var config = await _uow.Configuracion.GetAsync();
        if (config is null)
        {
            config = new Configuracion { RutaInbox = inbox, RutaOrganizado = organizado, RutaParaEliminar = paraEliminar };
            await _uow.Configuracion.AddAsync(config);
        }
        else
        {
            config.RutaInbox = inbox;
            config.RutaOrganizado = organizado;
            config.RutaParaEliminar = paraEliminar;
            _uow.Configuracion.Update(config);
        }

        await _uow.SaveChangesAsync();

        // v1.5 (RF-E09): dejar constancia de qué espacio usa estas carpetas.
        // Mejor esfuerzo: si no se puede escribir, no rompe el guardado.
        foreach (var ruta in new[] { inbox, organizado })
        {
            try { _fs.EscribirTexto(Path.Combine(ruta, ArchivoMarcador), _espacios.NombreActivo); }
            catch { /* marcador es una salvaguarda, no un requisito duro */ }
        }

        return new ConfiguracionDto(config.RutaInbox, config.RutaOrganizado, true,
            RutaParaEliminarEfectiva(config));
    }

    public async Task<Configuracion> ObtenerRequeridaAsync()
    {
        var config = await _uow.Configuracion.GetAsync();
        if (config is null)
            throw new ConflictException(
                "Aún no configuraste las rutas de inbox y carpeta organizada. Ve a Configuración.");
        return config;
    }

    /// <summary>¿"ruta" es igual a "posiblePadre" o está dentro de él?</summary>
    internal static bool EstaDentroDe(string ruta, string posiblePadre)
    {
        var r = Path.GetFullPath(ruta).TrimEnd(Path.DirectorySeparatorChar);
        var p = Path.GetFullPath(posiblePadre).TrimEnd(Path.DirectorySeparatorChar);
        return string.Equals(r, p, StringComparison.OrdinalIgnoreCase) ||
               r.StartsWith(p + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
