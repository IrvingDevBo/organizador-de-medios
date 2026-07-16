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
[Route("api/fechas")]
[Authorize]
public class FechasController : ControllerBase
{
    private readonly IActualizacionFechasService _service;

    public FechasController(IActualizacionFechasService service)
    {
        _service = service;
    }

    /// <summary>Inicia el lote sobre los links no consultados.</summary>
    [HttpPost("actualizar")]
    public async Task<IActionResult> Actualizar()
    {
        await _service.IniciarAsync();
        return Accepted();
    }

    /// <summary>Estado del lote (o el último terminado). 204 si nunca corrió.</summary>
    [HttpGet("actual")]
    public ActionResult<EstadoActualizacionFechasDto> Actual()
    {
        var estado = _service.Estado;
        return estado is null ? NoContent() : Ok(estado);
    }

    /// <summary>Cancela el lote en curso.</summary>
    [HttpPost("cancelar")]
    public IActionResult Cancelar()
    {
        _service.Cancelar();
        return NoContent();
    }
}
