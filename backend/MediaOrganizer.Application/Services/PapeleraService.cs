using MediaOrganizer.Application.DTOs.Configuracion;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

/// <summary>v1.4 — info de la carpeta "Para eliminar" para la UI.</summary>
public record PapeleraInfoDto(string Ruta, int CantidadArchivos);

public record VaciarPapeleraDto(int Enviados);

public interface IPapeleraService
{
    Task<PapeleraInfoDto> InfoAsync();

    /// <summary>RF-DEL04: abre la carpeta "Para eliminar" en el Explorador.</summary>
    Task AbrirAsync();

    /// <summary>
    /// RF-DEL06 (red de seguridad): manda TODO el contenido de "Para
    /// eliminar" a la Papelera de Windows — sigue sin ser borrado permanente.
    /// </summary>
    Task<VaciarPapeleraDto> VaciarAsync();
}

/// <summary>
/// v1.4 — PRD "papelera propia". Servicio chico y enfocado (SRP): solo
/// administra la carpeta de descartes; mover archivos HACIA ella lo hace
/// MediaItemService.EliminarAsync como parte de su flujo.
/// </summary>
public class PapeleraService : IPapeleraService
{
    private readonly IConfiguracionService _config;
    private readonly IFileSystemService _fs;

    public PapeleraService(IConfiguracionService config, IFileSystemService fs)
    {
        _config = config;
        _fs = fs;
    }

    private async Task<string> RutaAsync()
    {
        var config = await _config.ObtenerRequeridaAsync();
        return _config.RutaParaEliminarEfectiva(config);
    }

    public async Task<PapeleraInfoDto> InfoAsync()
    {
        var ruta = await RutaAsync();
        var cantidad = _fs.DirectorioExiste(ruta) ? _fs.ListarArchivos(ruta).Count : 0;
        return new PapeleraInfoDto(ruta, cantidad);
    }

    public async Task AbrirAsync()
    {
        var ruta = await RutaAsync();
        if (!_fs.DirectorioExiste(ruta)) _fs.CrearDirectorio(ruta);
        _fs.AbrirCarpetaEnExplorador(ruta);
    }

    public async Task<VaciarPapeleraDto> VaciarAsync()
    {
        var ruta = await RutaAsync();
        if (!_fs.DirectorioExiste(ruta)) return new VaciarPapeleraDto(0);

        var enviados = 0;
        foreach (var archivo in _fs.ListarArchivos(ruta))
        {
            try
            {
                _fs.EnviarAPapelera(archivo); // Papelera de Windows: recuperable
                enviados++;
            }
            catch { /* un archivo bloqueado no impide vaciar el resto */ }
        }
        return new VaciarPapeleraDto(enviados);
    }
}
