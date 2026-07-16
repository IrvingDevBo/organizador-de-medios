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
    public async Task<ActionResult<IngresarLinksResponse>> Ingresar(IngresarLinksRequest request) =>
        Ok(await _service.IngresarAsync(request));

    [HttpGet("pendientes")]
    public async Task<ActionResult<List<MediaItemDto>>> Pendientes() =>
        Ok(await _service.ListarPendientesAsync());

    // ─── v1.2: PRD "Links duplicados" ───

    /// <summary>Conteo previo para la confirmación (RF-DUP06): cuántos duplicados hay.</summary>
    [HttpGet("duplicados")]
    public async Task<ActionResult<DuplicadosPreviewDto>> ContarDuplicados() =>
        Ok(await _service.ContarDuplicadosAsync());

    /// <summary>
    /// Limpieza bajo demanda (RF-DUP05, decisión: solo con botón, nunca
    /// automática): conserva el más antiguo de cada grupo y traslada los
    /// datos parciales (RF-DUP07).
    /// </summary>
    [HttpPost("eliminar-duplicados")]
    public async Task<ActionResult<LimpiezaDuplicadosDto>> EliminarDuplicados() =>
        Ok(await _service.EliminarDuplicadosAsync());
}
