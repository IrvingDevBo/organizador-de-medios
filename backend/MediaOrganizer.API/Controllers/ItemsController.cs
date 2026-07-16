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
    public async Task<ActionResult<MediaItemDto>> Get(int id) =>
        Ok(await _service.GetAsync(id));

    /// <summary>Clasifica (o reclasifica) el item: mueve el archivo a la carpeta de la categoría.</summary>
    [HttpPost("{id:int}/classify")]
    public async Task<ActionResult<MediaItemDto>> Classify(int id, ClassifyRequest request) =>
        Ok(await _service.ClassifyAsync(id, request));

    /// <summary>Deja un link en la cola de pendientes.</summary>
    [HttpPost("{id:int}/pending")]
    public async Task<ActionResult<MediaItemDto>> MarkPending(int id) =>
        Ok(await _service.MarkPendingAsync(id));

    /// <summary>Cambia la calificación (1..5 o null para quitarla).</summary>
    [HttpPut("{id:int}/stars")]
    public async Task<ActionResult<MediaItemDto>> CambiarStars(int id, StarsRequest request) =>
        Ok(await _service.ChangeStarsAsync(id, request));

    /// <summary>Envía el archivo a la papelera de Windows y borra el registro.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }

    /// <summary>Abre el Explorador de Windows con el archivo seleccionado.</summary>
    [HttpPost("{id:int}/open-location")]
    public async Task<IActionResult> OpenLocation(int id)
    {
        await _service.OpenLocationAsync(id);
        return NoContent();
    }

    // ─────────────────────────── v1.1 ───────────────────────────

    /// <summary>Edita la descripción desde la biblioteca; re-sincroniza etiquetas (RF-F06).</summary>
    [HttpPut("{id:int}/description")]
    public async Task<ActionResult<MediaItemDto>> UpdateDescription(
        int id, UpdateDescriptionRequest request) =>
        Ok(await _service.UpdateDescriptionAsync(id, request));

    /// <summary>v1.3 — Obtiene la fecha de publicación de un link bajo demanda (RF-FP04).</summary>
    [HttpPost("{id:int}/published-date")]
    public async Task<ActionResult<PublishedDateResultDto>> ObtenerPublishedAt(int id) =>
        Ok(await _service.ObtenerPublishedAtAsync(id));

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
    [HttpPost("{id:int}/convert-to-video")]
    [RequestSizeLimit(2_147_483_648)]
    [RequestFormLimits(MultipartBodyLengthLimit = 2_147_483_648)]
    public async Task<ActionResult<MediaItemDto>> ConvertToVideo(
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
        var dto = await _service.ConvertLinkToVideoAsync(
            id, stream, archivo.FileName,
            new ClassifyRequest(categoriaId, estrellas, descripcion));

        return Ok(dto);
    }
}
