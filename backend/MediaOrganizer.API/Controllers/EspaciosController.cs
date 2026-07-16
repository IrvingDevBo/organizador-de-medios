using MediaOrganizer.Application.DTOs.Espacios;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// v1.5 — PRD "Espacios de trabajo".
/// [AllowAnonymous] a propósito (RF-E12): el LOGIN necesita listar y activar
/// espacios ANTES de que exista un token (el flujo es: elegir espacio →
/// credenciales → entrar). Estos endpoints solo administran el registro
/// (qué BD está activa); los DATOS de cada espacio siguen protegidos por
/// JWT, y el token queda atado a su espacio vía claim (ver Program.cs).
/// </summary>
[ApiController]
[Route("api/espacios")]
[AllowAnonymous]
public class EspaciosController : ControllerBase
{
    private readonly IEspaciosService _service;

    public EspaciosController(IEspaciosService service)
    {
        _service = service;
    }

    /// <summary>Lista de espacios con el activo marcado.</summary>
    [HttpGet]
    public ActionResult<EspaciosInfoDto> Listar() => Ok(_service.Listar());

    /// <summary>Crea un espacio nuevo (BD automática con migraciones) y lo activa.</summary>
    [HttpPost]
    public async Task<ActionResult<EspaciosInfoDto>> Crear(CrearEspacioRequest request) =>
        Ok(await _service.CrearYActivarAsync(request));

    /// <summary>Activa otro espacio: las siguientes peticiones van a SU base de datos.</summary>
    [HttpPost("activar")]
    public async Task<ActionResult<EspaciosInfoDto>> Activar(ActivarEspacioRequest request) =>
        Ok(await _service.ActivarAsync(request));

    /// <summary>Renombra un espacio (solo el nombre; su .db no se toca).</summary>
    [HttpPut("{nombre}")]
    public ActionResult<EspaciosInfoDto> Renombrar(string nombre, RenombrarEspacioRequest request) =>
        Ok(_service.Renombrar(nombre, request));

    /// <summary>Quita un espacio de la lista SIN borrar su .db ni sus carpetas.</summary>
    [HttpDelete("{nombre}")]
    public ActionResult<EspaciosInfoDto> Quitar(string nombre) =>
        Ok(_service.Quitar(nombre));
}
