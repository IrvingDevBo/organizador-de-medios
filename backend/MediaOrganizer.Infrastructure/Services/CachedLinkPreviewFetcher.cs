using System.Collections.Concurrent;
using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Common;
using Microsoft.Extensions.Options;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// v1.11 — Caché en memoria de las previews (PRD C6).
///
/// CONCEPTO: patrón DECORADOR. QUÉ: esta clase IMPLEMENTA ILinkPreviewFetcher
/// y a la vez ENVUELVE otro ILinkPreviewFetcher (el real). Añade el caché sin
/// tocar una línea de LinkPreviewFetcher, y quien lo usa (LinkPreviewService)
/// no se entera de que existe: pide una preview y no sabe si vino de la red o
/// de un diccionario. POR QUÉ: separa dos responsabilidades que cambian por
/// motivos distintos — cómo se consulta un sitio, y cuánto vale recordar la
/// respuesta (la "O" de SOLID: abierto a extensión, cerrado a modificación).
/// Quitar el caché es borrar una línea del registro de DI.
///
/// La clave es la URL NORMALIZADA (UrlNormalizer, v1.2): el mismo video
/// pegado con ?utm_source=… y sin él es el mismo video, y merece un solo
/// viaje a la red.
///
/// ⚠️ Los ❓ NO se cachean, a propósito. Un "unknown" es justo el caso que el
/// usuario querrá reintentar con el botón del PRD (C10) — casi siempre es un
/// timeout o la red. Si se cacheara, "Reintentar" devolvería el mismo fallo
/// guardado sin tocar la red: un botón que miente. Solo se guardan los
/// veredictos concluyentes (✅ / ⛔ / requiere login), que son los que no van a
/// cambiar en las próximas horas.
///
/// Sin librería nueva: un ConcurrentDictionary basta. IMemoryCache daría
/// desalojo por presión de memoria, pero implicaría otra dependencia para
/// guardar unos cientos de registros de texto en una app local.
/// </summary>
public class CachedLinkPreviewFetcher : ILinkPreviewFetcher
{
    private readonly ILinkPreviewFetcher _inner;
    private readonly DownloadSettings _settings;

    // ConcurrentDictionary y no Dictionary: varias peticiones del inbox pueden
    // pedir previews a la vez y un Dictionary se corrompe si dos hilos
    // escriben al mismo tiempo (el bug no da la cara en pruebas, da la cara
    // en uso real). Este servicio es Singleton: el caché vive lo que vive el
    // proceso de la API, que es exactamente lo que pide el PRD.
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    // Por encima de este tamaño se barren los vencidos antes de insertar. En
    // una sesión normal se revisan decenas de links; el espacio "videos" tiene
    // 13.123 items y nada impide recorrerlos todos en una tarde.
    private const int PruneThreshold = 500;

    public CachedLinkPreviewFetcher(ILinkPreviewFetcher inner, IOptions<DownloadSettings> settings)
    {
        _inner = inner;
        _settings = settings.Value;
    }

    private record CacheEntry(LinkPreviewResult Result, DateTime ExpiresAtUtc);

    public async Task<LinkPreviewResult> FetchAsync(string url, CancellationToken ct)
    {
        var key = UrlNormalizer.Normalize(url) ?? url;

        if (_cache.TryGetValue(key, out var entry))
        {
            if (entry.ExpiresAtUtc > DateTime.UtcNow) return entry.Result;
            _cache.TryRemove(key, out _); // vencida: fuera, y se vuelve a consultar
        }

        var result = await _inner.FetchAsync(url, ct);

        if (IsWorthCaching(result))
        {
            if (_cache.Count > PruneThreshold) PruneExpired();
            _cache[key] = new CacheEntry(
                result, DateTime.UtcNow.AddHours(_settings.PreviewCacheHours));
        }

        return result;
    }

    /// <summary>
    /// Solo los veredictos concluyentes. Un ❓ significa "no pudimos saber",
    /// y eso no es una respuesta que valga la pena recordar 24 horas.
    /// </summary>
    private static bool IsWorthCaching(LinkPreviewResult result) =>
        result.Availability != LinkAvailability.Unknown;

    private void PruneExpired()
    {
        var now = DateTime.UtcNow;
        foreach (var (key, entry) in _cache)
        {
            if (entry.ExpiresAtUtc <= now) _cache.TryRemove(key, out _);
        }
    }
}
