using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Descargas;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Enums;
using MediaOrganizer.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Application.Services;

public interface IDescargaService
{
    MotorDescargaDto Motor { get; }
    EstadoDescargaDto? Estado { get; }
    Task IniciarAsync(IniciarDescargaRequest request);
    void Cancelar();
}

/// <summary>
/// v1.2 — PRD "Descarga directa". Orquesta el ciclo completo:
/// descargar (yt-dlp) → convertir link→video → informar resultado.
///
/// CONCEPTO: servicio SINGLETON con estado + polling.
/// QUÉ: el PRD fija "una descarga a la vez" (4.5), así que UNA instancia
/// para toda la app guarda el estado de la descarga en curso; el frontend
/// lo consulta periódicamente (polling) para pintar el progreso.
/// POR QUÉ el baile con IServiceScopeFactory: un singleton vive más que un
/// request, pero el DbContext es Scoped (uno por request). Para tocar la BD
/// desde la tarea en segundo plano se crea un scope propio y de él se saca
/// un IMediaItemService fresco. Regla general de .NET: un singleton nunca
/// captura servicios scoped en el constructor.
///
/// Garantía RF-D08: nada se escribe fuera del área temporal hasta que la
/// descarga terminó bien; cancelación o fallo ⇒ se borra el subdirectorio
/// temporal y el link queda EXACTAMENTE como estaba.
/// </summary>
public class DescargaService : IDescargaService
{
    private readonly IVideoDownloader _downloader;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DescargaSettings _settings;

    private readonly object _lock = new();
    private EstadoDescargaDto? _estado;
    private CancellationTokenSource? _cts;
    private DateTime _ultimoProgreso;
    private bool _canceladoPorUsuario;

    public DescargaService(
        IVideoDownloader downloader,
        IServiceScopeFactory scopeFactory,
        IOptions<DescargaSettings> settings)
    {
        _downloader = downloader;
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
    }

    public MotorDescargaDto Motor => new(
        _downloader.MotorDisponible,
        _downloader.MotorDisponible ? null : _downloader.MotivoNoDisponible);

    public EstadoDescargaDto? Estado
    {
        get { lock (_lock) return _estado; }
    }

    public async Task IniciarAsync(IniciarDescargaRequest request)
    {
        if (!_downloader.MotorDisponible)
            throw new ConflictException(
                $"El motor de descarga no está disponible. {_downloader.MotivoNoDisponible}");

        lock (_lock)
        {
            if (_estado is { Fase: "descargando" or "guardando" })
                throw new ConflictException("Ya hay una descarga en curso. Espera a que termine o cancélala.");
            _estado = new EstadoDescargaDto(request.ItemId, "descargando", 0, null, null, null, null);
            _canceladoPorUsuario = false;
        }

        // Validar el link y la categoría ANTES de lanzar la descarga
        // (scope propio: estamos en un singleton, ver comentario de clase).
        string url;
        using (var scope = _scopeFactory.CreateScope())
        {
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var item = await uow.Items.GetByIdAsync(request.ItemId);
            if (item is null || item.Tipo != TipoItem.Link || item.Url is null)
            {
                lock (_lock) _estado = null;
                throw new ConflictException("El elemento no es un link válido.");
            }
            var categoria = await uow.Categorias.GetByIdAsync(request.CategoriaId);
            if (categoria is null)
            {
                lock (_lock) _estado = null;
                throw new NotFoundException("La categoría seleccionada no existe.");
            }
            url = item.Url;
        }

        _cts = new CancellationTokenSource();
        _ultimoProgreso = DateTime.UtcNow;

        // La descarga corre en segundo plano: la petición HTTP que la inició
        // vuelve enseguida y el frontend consulta el estado por polling.
        _ = Task.Run(() => EjecutarAsync(request, url, _cts.Token));
    }

    public void Cancelar()
    {
        lock (_lock)
        {
            if (_estado is not { Fase: "descargando" }) return;
            _canceladoPorUsuario = true;
        }
        _cts?.Cancel();
    }

    private async Task EjecutarAsync(IniciarDescargaRequest request, string url, CancellationToken ct)
    {
        // Subcarpeta temporal única por descarga: limpiarla borra todo rastro
        var carpetaTmp = Path.Combine(_settings.RutaTemporal, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpetaTmp);

        // Watchdog del PRD 4.5: sin progreso en N segundos → abortar
        using var watchdog = new CancellationTokenSource();
        var vigilancia = VigilarProgresoAsync(watchdog.Token);

        try
        {
            var progreso = new Progress<double>(pct =>
            {
                _ultimoProgreso = DateTime.UtcNow;
                lock (_lock)
                {
                    if (_estado is { Fase: "descargando" })
                        _estado = _estado with { Porcentaje = pct, Mensaje = $"Descargando… {pct:0}%" };
                }
            });

            var resultado = await _downloader.DescargarAsync(url, carpetaTmp, progreso, ct);

            if (!resultado.Exito)
            {
                Fallar(request.ItemId, resultado.TipoError ?? TipoErrorDescarga.Desconocido);
                return;
            }

            // Descarga OK → guardado automático (RF-D04) con scope propio
            lock (_lock)
                _estado = new EstadoDescargaDto(request.ItemId, "guardando", 100, "Guardando…", null, null, null);

            MediaItemDto dto;
            using (var scope = _scopeFactory.CreateScope())
            {
                var items = scope.ServiceProvider.GetRequiredService<IMediaItemService>();
                dto = await items.ConvertirLinkDesdeArchivoLocalAsync(
                    request.ItemId, resultado.RutaArchivo!,
                    new ClasificarRequest(request.CategoriaId, request.Estrellas, request.Descripcion));
            }

            lock (_lock)
                _estado = new EstadoDescargaDto(
                    request.ItemId, "exito", 100,
                    $"Video descargado y guardado en {dto.CategoriaNombre}.", null, null, dto);
        }
        catch (OperationCanceledException)
        {
            if (_canceladoPorUsuario)
            {
                // Cancelación limpia (RF-D08): sin estado de error, link intacto
                lock (_lock) _estado = null;
            }
            else
            {
                // La canceló el watchdog por falta de progreso
                Fallar(request.ItemId, TipoErrorDescarga.Red);
            }
        }
        catch (Exception ex)
        {
            Fallar(request.ItemId, TipoErrorDescarga.Desconocido, ex.Message);
        }
        finally
        {
            watchdog.Cancel();
            await vigilancia;
            // RF-D08: el área temporal de ESTA descarga se borra siempre
            try { if (Directory.Exists(carpetaTmp)) Directory.Delete(carpetaTmp, recursive: true); }
            catch { /* la limpieza global del arranque lo reintentará */ }
        }
    }

    private async Task VigilarProgresoAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
                if ((DateTime.UtcNow - _ultimoProgreso).TotalSeconds > _settings.TimeoutSinProgresoSegundos)
                {
                    _cts?.Cancel();
                    return;
                }
            }
        }
        catch (OperationCanceledException) { /* fin normal */ }
    }

    /// <summary>Mapeo tipo de error → mensajes del PRD 4.3/4.4 (título + motivo).</summary>
    private void Fallar(int itemId, TipoErrorDescarga tipo, string? detalle = null)
    {
        var (mensaje, motivo) = tipo switch
        {
            TipoErrorDescarga.NoEsVideo =>
                ("Este link no contiene un video.", (string?)null),
            TipoErrorDescarga.PrivadoOEliminado =>
                ("No fue posible descargar el video.", "El contenido es privado o fue eliminado."),
            TipoErrorDescarga.RequiereLogin =>
                ("No fue posible descargar el video.", "El contenido requiere iniciar sesión; no es posible descargarlo."),
            TipoErrorDescarga.NoPermitido =>
                ("No fue posible descargar el video.", "La plataforma no permite la descarga."),
            TipoErrorDescarga.Red =>
                ("No fue posible descargar el video.", "Falló la conexión — puedes reintentar."),
            TipoErrorDescarga.TamanoExcedido =>
                ("No fue posible descargar el video.", $"Supera el tamaño máximo configurado ({_settings.TamanoMaxMB} MB)."),
            _ => ("No fue posible descargar el video.", detalle)
        };

        lock (_lock)
            _estado = new EstadoDescargaDto(itemId, "error", 0, mensaje, motivo, tipo.ToString(), null);
    }
}
