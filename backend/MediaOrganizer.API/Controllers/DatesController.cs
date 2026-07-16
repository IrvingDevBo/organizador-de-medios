using MediaOrganizer.Application.DTOs.Fechas;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// v1.3 — PRD "Fecha de publicación", lote (RF-FP05). Mismo patrón que las
/// descargas: iniciar (vuelve al instante) + polling del estado + cancelar.
/// Una actualización a la vez; el estado vive en el servicio singleton.
/// </summary>
[ApiController]
[Route("api/dates")]
[Authorize]
public class DatesController : ControllerBase
{
    private readonly IDatesUpdateService _service;

    public DatesController(IDatesUpdateService service)
    {
        _service = service;
    }

    /// <summary>Inicia el lote sobre los links no consultados.</summary>
    [HttpPost("update")]
    public async Task<IActionResult> Update()
    {
        await _service.StartAsync();
        return Accepted();
    }

    /// <summary>Status del lote (o el último terminado). 204 si nunca corrió.</summary>
    [HttpGet("current")]
    public ActionResult<DatesUpdateStatusDto> Current()
    {
        var estado = _service.Status;
        return estado is null ? NoContent() : Ok(estado);
    }

    /// <summary>Cancela el lote en curso.</summary>
    [HttpPost("cancel")]
    public IActionResult Cancel()
    {
        _service.Cancel();
        return NoContent();
    }
}
