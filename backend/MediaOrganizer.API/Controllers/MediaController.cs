using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// RF-03/RF-04: sirve el contenido binario de videos e imágenes.
/// CONCEPTO: streaming con HTTP Range Requests.
/// "enableRangeProcessing: true" permite que el navegador pida fragmentos
/// del archivo ("bytes 1000000-2000000"), lo que hace posible SALTAR a
/// cualquier punto del video sin descargarlo entero — exactamente lo que
/// exige el PRD 10 para el player.
/// NOTA de auth: las etiquetas &lt;video&gt;/&lt;img&gt; no pueden mandar el header
/// Authorization, por eso este endpoint también acepta el token por query
/// string (?access_token=...); ver la configuración JwtBearer en Program.cs.
/// </summary>
[ApiController]
[Route("api/media")]
[Authorize]
public class MediaController : ControllerBase
{
    private readonly IMediaItemService _items;
    private static readonly FileExtensionContentTypeProvider TiposMime = new();

    public MediaController(IMediaItemService items)
    {
        _items = items;
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Servir(int id)
    {
        var item = await _items.ObtenerAsync(id);

        if (item.RutaActual is null || !System.IO.File.Exists(item.RutaActual))
            return NotFound(new { error = "El archivo no existe en el disco." });

        if (!TiposMime.TryGetContentType(item.RutaActual, out var contentType))
            contentType = "application/octet-stream";

        // v1.7 — FIX de un bug real (auto-bloqueo): con PhysicalFile, el
        // stream hacia el <video> mantenía el archivo bloqueado y CLASIFICAR
        // fallaba con "archivo en uso" mientras se reproducía — la app se
        // bloqueaba a sí misma. La clave es FileShare.Delete: en Windows,
        // mover/renombrar un archivo con handles abiertos SOLO se permite si
        // esos handles se abrieron compartiendo Delete. Con él, clasificar
        // mueve el archivo aunque se esté reproduciendo, y el stream abierto
        // sigue leyendo sin cortarse (el handle "sigue" al archivo).
        var stream = new FileStream(
            item.RutaActual, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);

        // File(stream, ...) conserva los range requests (saltar en el video),
        // igual que PhysicalFile; solo cambia CÓMO se abre el archivo.
        return File(stream, contentType, enableRangeProcessing: true);
    }
}
