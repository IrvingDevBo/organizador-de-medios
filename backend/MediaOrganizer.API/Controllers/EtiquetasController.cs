using MediaOrganizer.Application.DTOs.Etiquetas;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// v1.1 — RF-F07/RF-B08: etiquetas existentes con su conteo de uso.
/// Lo consumen el autocompletado del campo de descripción (al teclear #)
/// y el panel de etiquetas más usadas de la biblioteca.
/// </summary>
[ApiController]
[Route("api/etiquetas")]
[Authorize]
public class EtiquetasController : ControllerBase
{
    private readonly IEtiquetaService _service;

    public EtiquetasController(IEtiquetaService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<EtiquetaDto>>> Listar() =>
        Ok(await _service.ListarAsync());
}
