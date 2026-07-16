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
        var categories = await _uow.Categories.GetAllAsync();
        var result = new List<CategoryDto>();
        foreach (var c in categories.OrderBy(c => c.Name))
        {
            var count = await _uow.Items.CountByCategoryAsync(c.Id);
            result.Add(c.ToDto(count));
        }
        return result;
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request)
    {
        var name = request.Name.Trim();

        var existing = await _uow.Categories.GetByNameAsync(name);
        if (existing is not null)
            throw new ConflictException($"Ya existe la categoría \"{name}\".");

        var config = await _config.GetRequiredAsync();
        var folder = Path.Combine(config.OrganizedPath, name);
        if (!_fs.DirectoryExists(folder)) _fs.CreateDirectory(folder);

        var category = new Category
        {
            Name = name,
            Folder = folder,
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim() // v1.8
        };
        await _uow.Categories.AddAsync(category);
        await _uow.SaveChangesAsync();

        return category.ToDto(0);
    }

    public async Task<CategoryDto> RenameAsync(int id, UpdateCategoryRequest request)
    {
        var category = await _uow.Categories.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría no encontrada.");

        var newName = request.Name.Trim();
        var duplicate = await _uow.Categories.GetByNameAsync(newName);
        if (duplicate is not null && duplicate.Id != id)
            throw new ConflictException($"Ya existe la categoría \"{newName}\".");

        var config = await _config.GetRequiredAsync();
        var newFolder = Path.Combine(config.OrganizedPath, newName);

        // PRD 6.1: renombrar la categoría renombra su carpeta física
        if (!string.Equals(category.Folder, newFolder, StringComparison.OrdinalIgnoreCase)
            && _fs.DirectoryExists(category.Folder))
        {
            _fs.RenameDirectory(category.Folder, newFolder);
        }

        // Actualizar las rutas de los items que viven dentro de esa carpeta
        var items = await _uow.Items.GetAllAsync();
        foreach (var item in items.Where(i => i.CategoryId == id && i.CurrentPath is not null))
        {
            item.CurrentPath = Path.Combine(newFolder, Path.GetFileName(item.CurrentPath!));
            _uow.Items.Update(item);
        }

        category.Name = newName;
        category.Folder = newFolder;
        category.Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim(); // v1.8
        _uow.Categories.Update(category);
        await _uow.SaveChangesAsync();

        var count = await _uow.Items.CountByCategoryAsync(id);
        return category.ToDto(count);
    }

    public async Task DeleteAsync(int id)
    {
        var category = await _uow.Categories.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría no encontrada.");

        // Regla v1 (PRD 6.1): no eliminar categorías con contenido
        var count = await _uow.Items.CountByCategoryAsync(id);
        if (count > 0)
            throw new ConflictException(
                $"La categoría \"{category.Name}\" tiene {count} elemento(s). Reclasifícalos antes de eliminarla.");

        // La BD dice 0 items, pero la carpeta física podría tener archivos
        // agregados por fuera de la app (PRD 8.4): en ese caso Directory.Delete
        // lanza IOException. La traducimos a un mensaje claro en vez de un 500.
        if (_fs.DirectoryExists(category.Folder))
        {
            try
            {
                _fs.DeleteEmptyDirectory(category.Folder);
            }
            catch (IOException)
            {
                throw new ConflictException(
                    $"La carpeta de \"{category.Name}\" contiene archivos que la app no reconoce " +
                    $"(agregados por fuera). Vacíala manualmente antes de eliminar la categoría: {category.Folder}");
            }
        }

        _uow.Categories.Remove(category);
        await _uow.SaveChangesAsync();
    }
}
