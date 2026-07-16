using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>RF-02: escaneo del inbox (sincroniza disco ↔ BD y devuelve la cola).</summary>
[ApiController]
[Route("api/inbox")]
[Authorize]
public class InboxController : ControllerBase
{
    private readonly IInboxService _service;

    public InboxController(IInboxService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<MediaItemDto>>> Escanear() =>
        Ok(await _service.EscanearAsync());
}
