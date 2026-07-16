using MediaOrganizer.Application.DTOs.Settings;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// RF-01: rutas de inbox y carpeta organizada.
/// [Authorize] a nivel de clase: TODOS los endpoints exigen un JWT válido;
/// el middleware de autenticación rechaza con 401 antes de llegar aquí.
/// </summary>
[ApiController]
[Route("api/settings")]
[Authorize]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _service;

    public SettingsController(ISettingsService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<SettingsDto>> Get() =>
        Ok(await _service.GetAsync());

    [HttpPut]
    public async Task<ActionResult<SettingsDto>> Save(SaveSettingsRequest request) =>
        Ok(await _service.SaveAsync(request));
}
