using MediaOrganizer.Application.DTOs.Settings;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

/// <summary>v1.4 — info de la carpeta "Para eliminar" para la UI.</summary>
public record TrashInfoDto(string Ruta, int FileCount);

public record EmptyTrashDto(int Sent);

public interface ITrashService
{
    Task<TrashInfoDto> InfoAsync();

    /// <summary>RF-DEL04: abre la carpeta "Para eliminar" en el Explorador.</summary>
    Task OpenAsync();

    /// <summary>
    /// RF-DEL06 (red de seguridad): manda TODO el contenido de "Para
    /// eliminar" a la Papelera de Windows — sigue sin ser borrado permanente.
    /// </summary>
    Task<EmptyTrashDto> EmptyAsync();
}

/// <summary>
/// v1.4 — PRD "papelera propia". Servicio chico y enfocado (SRP): solo
/// administra la carpeta de descartes; mover archivos HACIA ella lo hace
/// MediaItemService.DeleteAsync como parte de su flujo.
/// </summary>
public class TrashService : ITrashService
{
    private readonly ISettingsService _config;
    private readonly IFileSystemService _fs;

    public TrashService(ISettingsService config, IFileSystemService fs)
    {
        _config = config;
        _fs = fs;
    }

    private async Task<string> RutaAsync()
    {
        var config = await _config.GetRequiredAsync();
        return _config.ToDeletePathEfectiva(config);
    }

    public async Task<TrashInfoDto> InfoAsync()
    {
        var ruta = await RutaAsync();
        var cantidad = _fs.DirectoryExists(ruta) ? _fs.ListFiles(ruta).Count : 0;
        return new TrashInfoDto(ruta, cantidad);
    }

    public async Task OpenAsync()
    {
        var ruta = await RutaAsync();
        if (!_fs.DirectoryExists(ruta)) _fs.CreateDirectory(ruta);
        _fs.OpenFolderInExplorer(ruta);
    }

    public async Task<EmptyTrashDto> EmptyAsync()
    {
        var ruta = await RutaAsync();
        if (!_fs.DirectoryExists(ruta)) return new EmptyTrashDto(0);

        var enviados = 0;
        foreach (var archivo in _fs.ListFiles(ruta))
        {
            try
            {
                _fs.SendToRecycleBin(archivo); // Papelera de Windows: recuperable
                enviados++;
            }
            catch { /* un archivo bloqueado no impide vaciar el resto */ }
        }
        return new EmptyTrashDto(enviados);
    }
}
