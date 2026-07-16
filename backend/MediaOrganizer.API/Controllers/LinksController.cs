using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.DTOs.Links;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>RF-09/RF-10: ingreso de links y cola de pendientes.</summary>
[ApiController]
[Route("api/links")]
[Authorize]
public class LinksController : ControllerBase
{
    private readonly ILinkService _service;

    public LinksController(ILinkService service)
    {
        _service = service;
    }

    /// <summary>
    /// Recibe texto libre (URLs pegadas o contenido de un export .txt de
    /// WhatsApp), extrae las URLs con regex y las agrega al inbox.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<AddLinksResponse>> AddLinks(AddLinksRequest request) =>
        Ok(await _service.AddLinksAsync(request));

    [HttpGet("pending")]
    public async Task<ActionResult<List<MediaItemDto>>> Pending() =>
        Ok(await _service.ListPendingAsync());

    // ─── v1.2: PRD "Links duplicados" ───

    /// <summary>Conteo previo para la confirmación (RF-DUP06): cuántos duplicados hay.</summary>
    [HttpGet("duplicates")]
    public async Task<ActionResult<DuplicatesPreviewDto>> ContarDuplicates() =>
        Ok(await _service.CountDuplicatesAsync());

    /// <summary>
    /// Limpieza bajo demanda (RF-DUP05, decisión: solo con botón, nunca
    /// automática): conserva el más antiguo de cada grupo y traslada los
    /// datos parciales (RF-DUP07).
    /// </summary>
    [HttpPost("remove-duplicates")]
    public async Task<ActionResult<DuplicatesCleanupDto>> EliminarDuplicates() =>
        Ok(await _service.RemoveDuplicatesAsync());
}
