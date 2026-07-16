using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>RF-11: biblioteca con filtros combinables vía query string.</summary>
[ApiController]
[Route("api/biblioteca")]
[Authorize]
public class BibliotecaController : ControllerBase
{
    private readonly IBibliotecaService _service;

    public BibliotecaController(IBibliotecaService service)
    {
        _service = service;
    }

    /// <summary>
    /// GET /api/biblioteca?categoriaId=1&amp;estrellasMin=4&amp;tipo=video&amp;q=receta
    /// [FromQuery]: model binding de query string a parámetros tipados.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<MediaItemDto>>> Buscar(
        [FromQuery] int? categoriaId,
        [FromQuery] int? estrellasMin,
        [FromQuery] string? tipo,
        [FromQuery] string? q) =>
        Ok(await _service.BuscarAsync(categoriaId, estrellasMin, tipo, q));
}
