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
/// DownloadService singleton.
/// </summary>
[ApiController]
[Route("api/downloads")]
[Authorize]
public class DownloadsController : ControllerBase
{
    private readonly IDownloadService _service;

    public DownloadsController(IDownloadService service)
    {
        _service = service;
    }

    /// <summary>¿Está disponible el motor (yt-dlp + ffmpeg en tools/)? La UI lo usa para habilitar el botón.</summary>
    [HttpGet("engine")]
    public ActionResult<DownloadEngineDto> Motor() => Ok(_service.Engine);

    /// <summary>Inicia la descarga con la clasificación ya elegida (RF-D01: categoría obligatoria).</summary>
    [HttpPost]
    public async Task<IActionResult> Iniciar(StartDownloadRequest request)
    {
        await _service.StartAsync(request);
        return Accepted(); // 202: aceptado, el resultado se consulta por polling
    }

    /// <summary>Status de la descarga en curso (o la última terminada). 204 si no hay ninguna.</summary>
    [HttpGet("current")]
    public ActionResult<DownloadStatusDto> Current()
    {
        var estado = _service.Status;
        return estado is null ? NoContent() : Ok(estado);
    }

    /// <summary>Cancela la descarga en curso (RF-D03/D08: limpia parciales, link intacto).</summary>
    [HttpPost("cancel")]
    public IActionResult Cancel()
    {
        _service.Cancel();
        return NoContent();
    }
}
