using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Categorias;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Application.Mapping;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface ICategoriaService
{
    Task<List<CategoriaDto>> ListarAsync();
    Task<CategoriaDto> CrearAsync(CrearCategoriaRequest request);
    Task<CategoriaDto> RenombrarAsync(int id, RenombrarCategoriaRequest request);
    Task EliminarAsync(int id);
}

/// <summary>
/// RF-08: CRUD de categorías con su carpeta física espejo (PRD 6.1).
/// Crear categoría = crear carpeta; renombrar = renombrar carpeta;
/// eliminar solo si no tiene contenido (regla v1 del PRD).
/// </summary>
public class CategoriaService : ICategoriaService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileSystemService _fs;
    private readonly IConfiguracionService _config;

    public CategoriaService(IUnitOfWork uow, IFileSystemService fs, IConfiguracionService config)
    {
        _uow = uow;
        _fs = fs;
        _config = config;
    }

    public async Task<List<CategoriaDto>> ListarAsync()
    {
        var categorias = await _uow.Categorias.GetAllAsync();
        var resultado = new List<CategoriaDto>();
        foreach (var c in categorias.OrderBy(c => c.Nombre))
        {
            var cantidad = await _uow.Items.ContarPorCategoriaAsync(c.Id);
            resultado.Add(c.ToDto(cantidad));
        }
        return resultado;
    }

    public async Task<CategoriaDto> CrearAsync(CrearCategoriaRequest request)
    {
        var nombre = request.Nombre.Trim();

        var existente = await _uow.Categorias.GetByNombreAsync(nombre);
        if (existente is not null)
            throw new ConflictException($"Ya existe la categoría \"{nombre}\".");

        var config = await _config.ObtenerRequeridaAsync();
        var carpeta = Path.Combine(config.RutaOrganizado, nombre);
        if (!_fs.DirectorioExiste(carpeta)) _fs.CrearDirectorio(carpeta);

        var categoria = new Categoria
        {
            Nombre = nombre,
            Carpeta = carpeta,
            Icono = string.IsNullOrWhiteSpace(request.Icono) ? null : request.Icono.Trim() // v1.8
        };
        await _uow.Categorias.AddAsync(categoria);
        await _uow.SaveChangesAsync();

        return categoria.ToDto(0);
    }

    public async Task<CategoriaDto> RenombrarAsync(int id, RenombrarCategoriaRequest request)
    {
        var categoria = await _uow.Categorias.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría no encontrada.");

        var nombreNuevo = request.Nombre.Trim();
        var duplicada = await _uow.Categorias.GetByNombreAsync(nombreNuevo);
        if (duplicada is not null && duplicada.Id != id)
            throw new ConflictException($"Ya existe la categoría \"{nombreNuevo}\".");

        var config = await _config.ObtenerRequeridaAsync();
        var carpetaNueva = Path.Combine(config.RutaOrganizado, nombreNuevo);

        // PRD 6.1: renombrar la categoría renombra su carpeta física
        if (!string.Equals(categoria.Carpeta, carpetaNueva, StringComparison.OrdinalIgnoreCase)
            && _fs.DirectorioExiste(categoria.Carpeta))
        {
            _fs.RenombrarDirectorio(categoria.Carpeta, carpetaNueva);
        }

        // Actualizar las rutas de los items que viven dentro de esa carpeta
        var items = await _uow.Items.GetAllAsync();
        foreach (var item in items.Where(i => i.CategoriaId == id && i.RutaActual is not null))
        {
            item.RutaActual = Path.Combine(carpetaNueva, Path.GetFileName(item.RutaActual!));
            _uow.Items.Update(item);
        }

        categoria.Nombre = nombreNuevo;
        categoria.Carpeta = carpetaNueva;
        categoria.Icono = string.IsNullOrWhiteSpace(request.Icono) ? null : request.Icono.Trim(); // v1.8
        _uow.Categorias.Update(categoria);
        await _uow.SaveChangesAsync();

        var cantidad = await _uow.Items.ContarPorCategoriaAsync(id);
        return categoria.ToDto(cantidad);
    }

    public async Task EliminarAsync(int id)
    {
        var categoria = await _uow.Categorias.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría no encontrada.");

        // Regla v1 (PRD 6.1): no eliminar categorías con contenido
        var cantidad = await _uow.Items.ContarPorCategoriaAsync(id);
        if (cantidad > 0)
            throw new ConflictException(
                $"La categoría \"{categoria.Nombre}\" tiene {cantidad} elemento(s). Reclasifícalos antes de eliminarla.");

        // La BD dice 0 items, pero la carpeta física podría tener archivos
        // agregados por fuera de la app (PRD 8.4): en ese caso Directory.Delete
        // lanza IOException. La traducimos a un mensaje claro en vez de un 500.
        if (_fs.DirectorioExiste(categoria.Carpeta))
        {
            try
            {
                _fs.EliminarDirectorioVacio(categoria.Carpeta);
            }
            catch (IOException)
            {
                throw new ConflictException(
                    $"La carpeta de \"{categoria.Nombre}\" contiene archivos que la app no reconoce " +
                    $"(agregados por fuera). Vacíala manualmente antes de eliminar la categoría: {categoria.Carpeta}");
            }
        }

        _uow.Categorias.Remove(categoria);
        await _uow.SaveChangesAsync();
    }
}
