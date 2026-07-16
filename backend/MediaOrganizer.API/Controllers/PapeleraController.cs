using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// v1.4 — PRD "papelera propia": gestión de la carpeta "Para eliminar"
/// donde caen los archivos descartados (el borrado definitivo lo hace el
/// usuario, manualmente o con Vaciar → Papelera de Windows).
/// </summary>
[ApiController]
[Route("api/papelera")]
[Authorize]
public class PapeleraController : ControllerBase
{
    private readonly IPapeleraService _service;

    public PapeleraController(IPapeleraService service)
    {
        _service = service;
    }

    /// <summary>Ruta efectiva y cuántos archivos esperan borrado.</summary>
    [HttpGet]
    public async Task<ActionResult<PapeleraInfoDto>> Info() => Ok(await _service.InfoAsync());

    /// <summary>Abre la carpeta en el Explorador de Windows (RF-DEL04).</summary>
    [HttpPost("abrir")]
    public async Task<IActionResult> Abrir()
    {
        await _service.AbrirAsync();
        return NoContent();
    }

    /// <summary>Manda todo su contenido a la Papelera de Windows (RF-DEL06).</summary>
    [HttpPost("vaciar")]
    public async Task<ActionResult<VaciarPapeleraDto>> Vaciar() => Ok(await _service.VaciarAsync());
}
