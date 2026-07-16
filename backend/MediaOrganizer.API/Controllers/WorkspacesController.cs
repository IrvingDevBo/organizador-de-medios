using MediaOrganizer.Application.DTOs.Workspaces;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// v1.5 — PRD "Workspaces de trabajo".
/// [AllowAnonymous] a propósito (RF-E12): el LOGIN necesita listar y activar
/// espacios ANTES de que exista un token (el flujo es: elegir espacio →
/// credenciales → entrar). Estos endpoints solo administran el registro
/// (qué BD está activa); los DATOS de cada espacio siguen protegidos por
/// JWT, y el token queda atado a su espacio vía claim (ver Program.cs).
/// </summary>
[ApiController]
[Route("api/workspaces")]
[AllowAnonymous]
public class WorkspacesController : ControllerBase
{
    private readonly IWorkspacesService _service;

    public WorkspacesController(IWorkspacesService service)
    {
        _service = service;
    }

    /// <summary>Lista de espacios con el activo marcado.</summary>
    [HttpGet]
    public ActionResult<WorkspacesInfoDto> List() => Ok(_service.List());

    /// <summary>Crea un espacio nuevo (BD automática con migraciones) y lo activa.</summary>
    [HttpPost]
    public async Task<ActionResult<WorkspacesInfoDto>> Create(CreateWorkspaceRequest request) =>
        Ok(await _service.CrearYActivateAsync(request));

    /// <summary>Activa otro espacio: las siguientes peticiones van a SU base de datos.</summary>
    [HttpPost("activate")]
    public async Task<ActionResult<WorkspacesInfoDto>> Activate(ActivateWorkspaceRequest request) =>
        Ok(await _service.ActivateAsync(request));

    /// <summary>Renombra un espacio (solo el nombre; su .db no se toca).</summary>
    [HttpPut("{nombre}")]
    public ActionResult<WorkspacesInfoDto> Rename(string nombre, RenameWorkspaceRequest request) =>
        Ok(_service.Rename(nombre, request));

    /// <summary>Quita un espacio de la lista SIN borrar su .db ni sus carpetas.</summary>
    [HttpDelete("{nombre}")]
    public ActionResult<WorkspacesInfoDto> Remove(string nombre) =>
        Ok(_service.Remove(nombre));
}
