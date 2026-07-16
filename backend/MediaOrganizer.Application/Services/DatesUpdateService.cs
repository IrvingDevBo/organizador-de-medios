using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Fechas;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Application.Services;

public interface IDatesUpdateService
{
    DatesUpdateStatusDto? Status { get; }
    Task StartAsync();
    void Cancel();
}

/// <summary>
/// v1.3 — PRD "Fecha de publicación", RF-FP05. Lote en segundo plano que
/// recorre los links no consultados y obtiene su fecha, con una PAUSA entre
/// cada uno (throttle, RF-FP06) para no gatillar límites de las plataformas.
///
/// Mismo patrón que DownloadService (singleton con estado + polling): el PRD
/// pide "una operación a la vez", así que UNA instancia guarda el progreso y
/// el frontend lo consulta periódicamente. Igual que allí, para tocar la BD
/// desde la tarea de fondo se abre un scope propio por cada link (el
/// DbContext e IMediaItemService son Scoped; este servicio es Singleton).
/// </summary>
public class DatesUpdateService : IDatesUpdateService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DownloadSettings _settings;

    private readonly object _lock = new();
    private DatesUpdateStatusDto? _estado;
    private CancellationTokenSource? _cts;

    public DatesUpdateService(
        IServiceScopeFactory scopeFactory, IOptions<DownloadSettings> settings)
    {
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
    }

    public DatesUpdateStatusDto? Status
    {
        get { lock (_lock) return _estado; }
    }

    public async Task StartAsync()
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
            var links = await uow.Items.GetLinksWithoutDateAsync();
            ids = links.Select(l => l.Id).ToList();
        }

        lock (_lock)
        {
            _estado = new DatesUpdateStatusDto(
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

    public void Cancel() => _cts?.Cancel();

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
                    estado = (await items.ObtenerPublishedAtAsync(id, ct)).Status;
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
                        Processed = procesados,
                        WithDate = conFecha,
                        WithoutDate = sinFecha,
                        Failed = fallidos,
                        Message = $"Procesando {procesados} de {ids.Count}…"
                    };
                }

                // Throttle entre links (RF-FP06): respiro para la plataforma
                if (procesados < ids.Count)
                    await Task.Delay(_settings.DatesThrottleMs, ct);
            }

            lock (_lock)
                _estado = _estado! with
                {
                    Fase = "completado",
                    Message = $"Listo: {conFecha} con fecha, {sinFecha} sin fecha, {fallidos} fallidos."
                };
        }
        catch (OperationCanceledException)
        {
            lock (_lock)
                _estado = _estado! with
                {
                    Fase = "cancelado",
                    Message = $"Cancelado tras {procesados} de {ids.Count}."
                };
        }
    }
}
