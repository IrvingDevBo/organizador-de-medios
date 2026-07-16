using MediaOrganizer.Application.DTOs.Configuracion;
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
[Route("api/configuracion")]
[Authorize]
public class ConfiguracionController : ControllerBase
{
    private readonly IConfiguracionService _service;

    public ConfiguracionController(IConfiguracionService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ConfiguracionDto>> Obtener() =>
        Ok(await _service.ObtenerAsync());

    [HttpPut]
    public async Task<ActionResult<ConfiguracionDto>> Guardar(GuardarConfiguracionRequest request) =>
        Ok(await _service.GuardarAsync(request));
}
