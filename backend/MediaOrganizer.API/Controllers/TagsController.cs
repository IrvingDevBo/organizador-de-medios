using MediaOrganizer.Application.DTOs.Tags;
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
[Route("api/tags")]
[Authorize]
public class TagsController : ControllerBase
{
    private readonly ITagService _service;

    public TagsController(ITagService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<TagDto>>> List() =>
        Ok(await _service.ListAsync());
}
