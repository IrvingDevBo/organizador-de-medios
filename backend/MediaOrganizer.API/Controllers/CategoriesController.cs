using MediaOrganizer.Application.DTOs.Categories;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>RF-08: CRUD de categorías (con carpeta física espejo).</summary>
[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _service;

    public CategoriesController(ICategoryService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> List() =>
        Ok(await _service.ListAsync());

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryRequest request) =>
        Ok(await _service.CreateAsync(request));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoryDto>> Rename(int id, UpdateCategoryRequest request) =>
        Ok(await _service.RenameAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return NoContent(); // 204: éxito sin cuerpo, semántica REST correcta
    }
}
