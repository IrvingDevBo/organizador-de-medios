using MediaOrganizer.Application.DTOs.Descargas;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// v1.2 — PRD "Descarga directa". El patrón es iniciar + polling:
/// POST inicia la descarga (vuelve al instante), GET /actual se consulta
/// periódicamente para el progreso, POST /cancelar la aborta.
/// Una sola descarga a la vez (PRD 4.5): el estado vive en el
/// DescargaService singleton.
/// </summary>
[ApiController]
[Route("api/descargas")]
[Authorize]
public class DescargasController : ControllerBase
{
    private readonly IDescargaService _service;

    public DescargasController(IDescargaService service)
    {
        _service = service;
    }

    /// <summary>¿Está disponible el motor (yt-dlp + ffmpeg en tools/)? La UI lo usa para habilitar el botón.</summary>
    [HttpGet("motor")]
    public ActionResult<MotorDescargaDto> Motor() => Ok(_service.Motor);

    /// <summary>Inicia la descarga con la clasificación ya elegida (RF-D01: categoría obligatoria).</summary>
    [HttpPost]
    public async Task<IActionResult> Iniciar(IniciarDescargaRequest request)
    {
        await _service.IniciarAsync(request);
        return Accepted(); // 202: aceptado, el resultado se consulta por polling
    }

    /// <summary>Estado de la descarga en curso (o la última terminada). 204 si no hay ninguna.</summary>
    [HttpGet("actual")]
    public ActionResult<EstadoDescargaDto> Actual()
    {
        var estado = _service.Estado;
        return estado is null ? NoContent() : Ok(estado);
    }

    /// <summary>Cancela la descarga en curso (RF-D03/D08: limpia parciales, link intacto).</summary>
    [HttpPost("cancelar")]
    public IActionResult Cancelar()
    {
        _service.Cancelar();
        return NoContent();
    }
}
