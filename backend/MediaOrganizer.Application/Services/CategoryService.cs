using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Categories;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Application.Mapping;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface ICategoryService
{
    Task<List<CategoryDto>> ListAsync();
    Task<CategoryDto> CreateAsync(CreateCategoryRequest request);
    Task<CategoryDto> RenameAsync(int id, UpdateCategoryRequest request);
    Task DeleteAsync(int id);
}

/// <summary>
/// RF-08: CRUD de categorías con su carpeta física espejo (PRD 6.1).
/// Crear categoría = crear carpeta; renombrar = renombrar carpeta;
/// eliminar solo si no tiene contenido (regla v1 del PRD).
/// </summary>
public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileSystemService _fs;
    private readonly ISettingsService _config;

    public CategoryService(IUnitOfWork uow, IFileSystemService fs, ISettingsService config)
    {
        _uow = uow;
        _fs = fs;
        _config = config;
    }

    public async Task<List<CategoryDto>> ListAsync()
    {
        var categorias = await _uow.Categories.GetAllAsync();
        var resultado = new List<CategoryDto>();
        foreach (var c in categorias.OrderBy(c => c.Name))
        {
            var cantidad = await _uow.Items.CountByCategoryAsync(c.Id);
            resultado.Add(c.ToDto(cantidad));
        }
        return resultado;
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request)
    {
        var nombre = request.Name.Trim();

        var existente = await _uow.Categories.GetByNameAsync(nombre);
        if (existente is not null)
            throw new ConflictException($"Ya existe la categoría \"{nombre}\".");

        var config = await _config.GetRequiredAsync();
        var carpeta = Path.Combine(config.OrganizedPath, nombre);
        if (!_fs.DirectoryExists(carpeta)) _fs.CreateDirectory(carpeta);

        var categoria = new Category
        {
            Name = nombre,
            Folder = carpeta,
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim() // v1.8
        };
        await _uow.Categories.AddAsync(categoria);
        await _uow.SaveChangesAsync();

        return categoria.ToDto(0);
    }

    public async Task<CategoryDto> RenameAsync(int id, UpdateCategoryRequest request)
    {
        var categoria = await _uow.Categories.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría no encontrada.");

        var nombreNuevo = request.Name.Trim();
        var duplicada = await _uow.Categories.GetByNameAsync(nombreNuevo);
        if (duplicada is not null && duplicada.Id != id)
            throw new ConflictException($"Ya existe la categoría \"{nombreNuevo}\".");

        var config = await _config.GetRequiredAsync();
        var carpetaNueva = Path.Combine(config.OrganizedPath, nombreNuevo);

        // PRD 6.1: renombrar la categoría renombra su carpeta física
        if (!string.Equals(categoria.Folder, carpetaNueva, StringComparison.OrdinalIgnoreCase)
            && _fs.DirectoryExists(categoria.Folder))
        {
            _fs.RenameDirectorio(categoria.Folder, carpetaNueva);
        }

        // Actualizar las rutas de los items que viven dentro de esa carpeta
        var items = await _uow.Items.GetAllAsync();
        foreach (var item in items.Where(i => i.CategoryId == id && i.CurrentPath is not null))
        {
            item.CurrentPath = Path.Combine(carpetaNueva, Path.GetFileName(item.CurrentPath!));
            _uow.Items.Update(item);
        }

        categoria.Name = nombreNuevo;
        categoria.Folder = carpetaNueva;
        categoria.Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim(); // v1.8
        _uow.Categories.Update(categoria);
        await _uow.SaveChangesAsync();

        var cantidad = await _uow.Items.CountByCategoryAsync(id);
        return categoria.ToDto(cantidad);
    }

    public async Task DeleteAsync(int id)
    {
        var categoria = await _uow.Categories.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría no encontrada.");

        // Regla v1 (PRD 6.1): no eliminar categorías con contenido
        var cantidad = await _uow.Items.CountByCategoryAsync(id);
        if (cantidad > 0)
            throw new ConflictException(
                $"La categoría \"{categoria.Name}\" tiene {cantidad} elemento(s). Reclasifícalos antes de eliminarla.");

        // La BD dice 0 items, pero la carpeta física podría tener archivos
        // agregados por fuera de la app (PRD 8.4): en ese caso Directory.Delete
        // lanza IOException. La traducimos a un mensaje claro en vez de un 500.
        if (_fs.DirectoryExists(categoria.Folder))
        {
            try
            {
                _fs.DeleteEmptyDirectory(categoria.Folder);
            }
            catch (IOException)
            {
                throw new ConflictException(
                    $"La carpeta de \"{categoria.Name}\" contiene archivos que la app no reconoce " +
                    $"(agregados por fuera). Vacíala manualmente antes de eliminar la categoría: {categoria.Folder}");
            }
        }

        _uow.Categories.Remove(categoria);
        await _uow.SaveChangesAsync();
    }
}
