using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Espacios;
using MediaOrganizer.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MediaOrganizer.Application.Services;

public interface IEspaciosService
{
    EspaciosInfoDto Listar();
    Task<EspaciosInfoDto> CrearYActivarAsync(CrearEspacioRequest request);
    Task<EspaciosInfoDto> ActivarAsync(ActivarEspacioRequest request);
    EspaciosInfoDto Renombrar(string nombre, RenombrarEspacioRequest request);
    EspaciosInfoDto Quitar(string nombre);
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
public class EspaciosService : IEspaciosService
{
    private readonly IEspacioRegistro _registro;
    private readonly IMigradorBd _migrador;
    private readonly IDescargaService _descargas;
    private readonly IActualizacionFechasService _fechas;
    private readonly IServiceScopeFactory _scopeFactory;

    public EspaciosService(
        IEspacioRegistro registro,
        IMigradorBd migrador,
        IDescargaService descargas,
        IActualizacionFechasService fechas,
        IServiceScopeFactory scopeFactory)
    {
        _registro = registro;
        _migrador = migrador;
        _descargas = descargas;
        _fechas = fechas;
        _scopeFactory = scopeFactory;
    }

    public EspaciosInfoDto Listar() => ADto();

    public async Task<EspaciosInfoDto> CrearYActivarAsync(CrearEspacioRequest request)
    {
        VerificarSinOperacionesEnCurso();
        var espacio = _registro.Crear(request.Nombre.Trim());
        return await ActivarInternoAsync(espacio.Nombre);
    }

    public async Task<EspaciosInfoDto> ActivarAsync(ActivarEspacioRequest request)
    {
        var nombre = request.Nombre.Trim();
        if (string.Equals(nombre, _registro.NombreActivo, StringComparison.OrdinalIgnoreCase))
            return ADto(); // ya es el activo: nada que hacer

        VerificarSinOperacionesEnCurso();
        return await ActivarInternoAsync(nombre);
    }

    public EspaciosInfoDto Renombrar(string nombre, RenombrarEspacioRequest request)
    {
        _registro.Renombrar(nombre.Trim(), request.NuevoNombre.Trim());
        return ADto();
    }

    public EspaciosInfoDto Quitar(string nombre)
    {
        _registro.Quitar(nombre.Trim());
        return ADto();
    }

    private async Task<EspaciosInfoDto> ActivarInternoAsync(string nombre)
    {
        _registro.Activar(nombre);

        // Preparar la BD destino como en el arranque: crear/migrar y
        // completar datos derivados. Ambas operaciones son idempotentes.
        await _migrador.MigrarBdActivaAsync();
        using (var scope = _scopeFactory.CreateScope())
        {
            var links = scope.ServiceProvider.GetRequiredService<ILinkService>();
            await links.BackfillUrlsNormalizadasAsync();
        }

        return ADto();
    }

    /// <summary>RF-E08: cambiar de BD con una descarga o lote en curso escribiría en la biblioteca equivocada.</summary>
    private void VerificarSinOperacionesEnCurso()
    {
        if (_descargas.Estado is { Fase: "descargando" or "guardando" })
            throw new ConflictException(
                "Hay una descarga en curso. Espera a que termine (o cancélala) antes de cambiar de espacio.");
        if (_fechas.Estado is { Fase: "procesando" })
            throw new ConflictException(
                "Hay una actualización de fechas en curso. Espera o cancélala antes de cambiar de espacio.");
    }

    private EspaciosInfoDto ADto()
    {
        var activo = _registro.NombreActivo;
        return new EspaciosInfoDto(
            activo,
            _registro.Listar()
                .Select(e => new EspacioDto(e.Nombre, e.Archivo, e.Nombre == activo))
                .ToList());
    }
}
