using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.DTOs.Etiquetas;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface IEtiquetaService
{
    Task<List<EtiquetaDto>> ListarAsync();

    /// <summary>
    /// Sincroniza las etiquetas de un item con los hashtags de su
    /// descripción (RF-F02 al clasificar, RF-F06 al editar). El texto es la
    /// fuente de verdad: hashtag quitado del texto = etiqueta quitada.
    /// NO llama SaveChanges: participa de la transacción del caso de uso
    /// que lo invoque (Unit of Work).
    /// </summary>
    Task SincronizarAsync(MediaItem item);
}

/// <summary>
/// v1.1 — PRD "Formato híbrido de descripción".
/// Administra el ciclo de vida de las etiquetas globales.
/// </summary>
public class EtiquetaService : IEtiquetaService
{
    private readonly IUnitOfWork _uow;

    public EtiquetaService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<List<EtiquetaDto>> ListarAsync()
    {
        var lista = await _uow.Etiquetas.ListarConConteoAsync();
        return lista
            .Where(x => x.Conteo > 0)
            .OrderByDescending(x => x.Conteo)
            .ThenBy(x => x.Etiqueta.Nombre)
            .Select(x => new EtiquetaDto(x.Etiqueta.Nombre, x.Etiqueta.Display, x.Conteo))
            .ToList();
    }

    public async Task SincronizarAsync(MediaItem item)
    {
        // El item debe venir con ItemEtiquetas cargadas (GetConEtiquetasAsync)
        var deseadas = HashtagExtractor.Extraer(item.Descripcion);
        var nombresDeseados = deseadas.Select(d => d.Nombre).ToHashSet();

        // 1) Quitar las asociaciones cuyo hashtag ya no está en el texto
        var sobrantes = item.ItemEtiquetas
            .Where(ie => !nombresDeseados.Contains(ie.Etiqueta.Nombre))
            .ToList();
        foreach (var s in sobrantes) item.ItemEtiquetas.Remove(s);

        // 2) Agregar las nuevas (creando la etiqueta global si no existía)
        var actuales = item.ItemEtiquetas.Select(ie => ie.Etiqueta.Nombre).ToHashSet();
        foreach (var (nombre, display) in deseadas)
        {
            if (actuales.Contains(nombre)) continue;

            var etiqueta = await _uow.Etiquetas.GetByNombreAsync(nombre);
            if (etiqueta is null)
            {
                etiqueta = new Etiqueta { Nombre = nombre, Display = display };
                await _uow.Etiquetas.AddAsync(etiqueta);
            }
            item.ItemEtiquetas.Add(new ItemEtiqueta { Item = item, Etiqueta = etiqueta });
        }
    }
}
