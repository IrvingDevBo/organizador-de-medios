using MediaOrganizer.Application.DTOs.Categorias;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>RF-08: CRUD de categorías (con carpeta física espejo).</summary>
[ApiController]
[Route("api/categorias")]
[Authorize]
public class CategoriasController : ControllerBase
{
    private readonly ICategoriaService _service;

    public CategoriasController(ICategoriaService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoriaDto>>> Listar() =>
        Ok(await _service.ListarAsync());

    [HttpPost]
    public async Task<ActionResult<CategoriaDto>> Crear(CrearCategoriaRequest request) =>
        Ok(await _service.CrearAsync(request));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoriaDto>> Renombrar(int id, RenombrarCategoriaRequest request) =>
        Ok(await _service.RenombrarAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _service.EliminarAsync(id);
        return NoContent(); // 204: éxito sin cuerpo, semántica REST correcta
    }
}
