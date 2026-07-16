using MediaOrganizer.Application.DTOs.Fechas;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// Acciones sobre un item: clasificar/reclasificar (RF-05/06/12), estrellas,
/// pendiente (RF-10), eliminar a papelera (RF-13) y abrir ubicación (RF-15).
/// </summary>
[ApiController]
[Route("api/items")]
[Authorize]
public class ItemsController : ControllerBase
{
    private readonly IMediaItemService _service;

    public ItemsController(IMediaItemService service)
    {
        _service = service;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MediaItemDto>> Obtener(int id) =>
        Ok(await _service.ObtenerAsync(id));

    /// <summary>Clasifica (o reclasifica) el item: mueve el archivo a la carpeta de la categoría.</summary>
    [HttpPost("{id:int}/clasificar")]
    public async Task<ActionResult<MediaItemDto>> Clasificar(int id, ClasificarRequest request) =>
        Ok(await _service.ClasificarAsync(id, request));

    /// <summary>Deja un link en la cola de pendientes.</summary>
    [HttpPost("{id:int}/pendiente")]
    public async Task<ActionResult<MediaItemDto>> MarcarPendiente(int id) =>
        Ok(await _service.MarcarPendienteAsync(id));

    /// <summary>Cambia la calificación (1..5 o null para quitarla).</summary>
    [HttpPut("{id:int}/estrellas")]
    public async Task<ActionResult<MediaItemDto>> CambiarEstrellas(int id, EstrellasRequest request) =>
        Ok(await _service.CambiarEstrellasAsync(id, request));

    /// <summary>Envía el archivo a la papelera de Windows y borra el registro.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _service.EliminarAsync(id);
        return NoContent();
    }

    /// <summary>Abre el Explorador de Windows con el archivo seleccionado.</summary>
    [HttpPost("{id:int}/abrir-ubicacion")]
    public async Task<IActionResult> AbrirUbicacion(int id)
    {
        await _service.AbrirUbicacionAsync(id);
        return NoContent();
    }

    // ─────────────────────────── v1.1 ───────────────────────────

    /// <summary>Edita la descripción desde la biblioteca; re-sincroniza etiquetas (RF-F06).</summary>
    [HttpPut("{id:int}/descripcion")]
    public async Task<ActionResult<MediaItemDto>> ActualizarDescripcion(
        int id, ActualizarDescripcionRequest request) =>
        Ok(await _service.ActualizarDescripcionAsync(id, request));

    /// <summary>v1.3 — Obtiene la fecha de publicación de un link bajo demanda (RF-FP04).</summary>
    [HttpPost("{id:int}/fecha-publicacion")]
    public async Task<ActionResult<ResultadoFechaDto>> ObtenerFechaPublicacion(int id) =>
        Ok(await _service.ObtenerFechaPublicacionAsync(id));

    /// <summary>
    /// Convierte un link en video (PRD link→video, RF-L04).
    /// CONCEPTO: multipart/form-data — el único formato HTTP que permite
    /// enviar un ARCHIVO binario junto con campos de texto en una sola
    /// petición. [FromForm] hace el model binding del formulario e
    /// IFormFile representa el archivo subido (se lee como stream, sin
    /// cargarlo entero en memoria).
    /// Los atributos de límite elevan el tope por defecto de ASP.NET
    /// (~28 MB), demasiado pequeño para videos — aquí hasta 2 GB.
    /// </summary>
    [HttpPost("{id:int}/convertir-a-video")]
    [RequestSizeLimit(2_147_483_648)]
    [RequestFormLimits(MultipartBodyLengthLimit = 2_147_483_648)]
    public async Task<ActionResult<MediaItemDto>> ConvertirAVideo(
        int id,
        IFormFile archivo,
        [FromForm] int categoriaId,
        [FromForm] int? estrellas,
        [FromForm] string? descripcion)
    {
        if (archivo is null || archivo.Length == 0)
            return BadRequest(new { error = "Debes adjuntar un archivo de video." });

        // El stream del archivo subido se pasa a la capa Application, que no
        // conoce IFormFile (tipo de ASP.NET): separación de capas intacta.
        await using var stream = archivo.OpenReadStream();
        var dto = await _service.ConvertirLinkAVideoAsync(
            id, stream, archivo.FileName,
            new ClasificarRequest(categoriaId, estrellas, descripcion));

        return Ok(dto);
    }
}
