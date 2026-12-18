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
[Route("api/trash")]
[Authorize]
public class TrashController : ControllerBase
{
    private readonly ITrashService _service;

    public TrashController(ITrashService service)
    {
        _service = service;
    }

    /// <summary>Ruta efectiva y cuántos archivos esperan borrado.</summary>
    [HttpGet]
    public async Task<ActionResult<TrashInfoDto>> Info() => Ok(await _service.InfoAsync());

    /// <summary>Abre la carpeta en el Explorador de Windows (RF-DEL04).</summary>
    [HttpPost("open")]
    public async Task<IActionResult> Open()
    {
        await _service.OpenAsync();
        return NoContent();
    }

    /// <summary>Manda todo su contenido a la Papelera de Windows (RF-DEL06).</summary>
    [HttpPost("empty")]
    // Se llama EmptyTrash (no Empty) para no ocultar ControllerBase.Empty
    // (aviso CS0108). La ruta HTTP la fija el atributo: sigue siendo /empty.
    public async Task<ActionResult<EmptyTrashDto>> EmptyTrash() => Ok(await _service.EmptyAsync());
}
