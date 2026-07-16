using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Fechas;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Application.Services;

public interface IActualizacionFechasService
{
    EstadoActualizacionFechasDto? Estado { get; }
    Task IniciarAsync();
    void Cancelar();
}

/// <summary>
/// v1.3 — PRD "Fecha de publicación", RF-FP05. Lote en segundo plano que
/// recorre los links no consultados y obtiene su fecha, con una PAUSA entre
/// cada uno (throttle, RF-FP06) para no gatillar límites de las plataformas.
///
/// Mismo patrón que DescargaService (singleton con estado + polling): el PRD
/// pide "una operación a la vez", así que UNA instancia guarda el progreso y
/// el frontend lo consulta periódicamente. Igual que allí, para tocar la BD
/// desde la tarea de fondo se abre un scope propio por cada link (el
/// DbContext e IMediaItemService son Scoped; este servicio es Singleton).
/// </summary>
public class ActualizacionFechasService : IActualizacionFechasService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DescargaSettings _settings;

    private readonly object _lock = new();
    private EstadoActualizacionFechasDto? _estado;
    private CancellationTokenSource? _cts;

    public ActualizacionFechasService(
        IServiceScopeFactory scopeFactory, IOptions<DescargaSettings> settings)
    {
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
    }

    public EstadoActualizacionFechasDto? Estado
    {
        get { lock (_lock) return _estado; }
    }

    public async Task IniciarAsync()
    {
        lock (_lock)
        {
            if (_estado is { Fase: "procesando" })
                throw new ConflictException("Ya hay una actualización de fechas en curso.");
        }

        // Cargar los ids a procesar en un scope propio (singleton → scoped)
        List<int> ids;
        using (var scope = _scopeFactory.CreateScope())
        {
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var links = await uow.Items.GetLinksSinFechaAsync();
            ids = links.Select(l => l.Id).ToList();
        }

        lock (_lock)
        {
            _estado = new EstadoActualizacionFechasDto(
                "procesando", ids.Count, 0, 0, 0, 0,
                ids.Count == 0 ? "No hay links pendientes de consultar." : "Procesando…");
        }

        if (ids.Count == 0)
        {
            lock (_lock) _estado = _estado! with { Fase = "completado" };
            return;
        }

        _cts = new CancellationTokenSource();
        _ = Task.Run(() => EjecutarAsync(ids, _cts.Token));
    }

    public void Cancelar() => _cts?.Cancel();

    private async Task EjecutarAsync(List<int> ids, CancellationToken ct)
    {
        var conFecha = 0;
        var sinFecha = 0;
        var fallidos = 0;
        var procesados = 0;

        try
        {
            foreach (var id in ids)
            {
                ct.ThrowIfCancellationRequested();

                string estado;
                try
                {
                    // Scope fresco por link: cada uno es su propia unidad de trabajo
                    using var scope = _scopeFactory.CreateScope();
                    var items = scope.ServiceProvider.GetRequiredService<IMediaItemService>();
                    estado = (await items.ObtenerFechaPublicacionAsync(id, ct)).Estado;
                }
                catch (OperationCanceledException)
                {
                    throw; // cancelación del lote: propagar, no contar como fallido
                }
                catch
                {
                    estado = "fallo"; // un link problemático no tumba el lote
                }

                // Si cancelaron mientras consultábamos este link, salir sin contarlo
                ct.ThrowIfCancellationRequested();

                switch (estado)
                {
                    case "obtenida": conFecha++; break;
                    case "sin_fecha": sinFecha++; break;
                    default: fallidos++; break;
                }
                procesados++;
                lock (_lock)
                {
                    _estado = _estado! with
                    {
                        Procesados = procesados,
                        ConFecha = conFecha,
                        SinFecha = sinFecha,
                        Fallidos = fallidos,
                        Mensaje = $"Procesando {procesados} de {ids.Count}…"
                    };
                }

                // Throttle entre links (RF-FP06): respiro para la plataforma
                if (procesados < ids.Count)
                    await Task.Delay(_settings.ThrottleFechasMs, ct);
            }

            lock (_lock)
                _estado = _estado! with
                {
                    Fase = "completado",
                    Mensaje = $"Listo: {conFecha} con fecha, {sinFecha} sin fecha, {fallidos} fallidos."
                };
        }
        catch (OperationCanceledException)
        {
            lock (_lock)
                _estado = _estado! with
                {
                    Fase = "cancelado",
                    Mensaje = $"Cancelado tras {procesados} de {ids.Count}."
                };
        }
    }
}
