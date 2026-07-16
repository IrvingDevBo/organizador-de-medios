using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>RF-11: biblioteca con filtros combinables vía query string.</summary>
[ApiController]
[Route("api/library")]
[Authorize]
public class LibraryController : ControllerBase
{
    private readonly ILibraryService _service;

    public LibraryController(ILibraryService service)
    {
        _service = service;
    }

    /// <summary>
    /// GET /api/biblioteca?categoriaId=1&amp;estrellasMin=4&amp;tipo=video&amp;q=receta
    /// [FromQuery]: model binding de query string a parámetros tipados.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<MediaItemDto>>> Search(
        [FromQuery] int? categoryId,
        [FromQuery] int? minStars,
        [FromQuery] string? type,
        [FromQuery] string? q) =>
        Ok(await _service.SearchAsync(categoryId, minStars, type, q));
}
