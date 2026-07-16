using MediaOrganizer.Application.DTOs.Settings;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

/// <summary>v1.4 — info de la carpeta "Para eliminar" para la UI.</summary>
public record TrashInfoDto(string Path, int FileCount);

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

    private async Task<string> PathAsync()
    {
        var config = await _config.GetRequiredAsync();
        return _config.EffectiveToDeletePath(config);
    }

    public async Task<TrashInfoDto> InfoAsync()
    {
        var path = await PathAsync();
        var count = _fs.DirectoryExists(path) ? _fs.ListFiles(path).Count : 0;
        return new TrashInfoDto(path, count);
    }

    public async Task OpenAsync()
    {
        var path = await PathAsync();
        if (!_fs.DirectoryExists(path)) _fs.CreateDirectory(path);
        _fs.OpenFolderInExplorer(path);
    }

    public async Task<EmptyTrashDto> EmptyAsync()
    {
        var path = await PathAsync();
        if (!_fs.DirectoryExists(path)) return new EmptyTrashDto(0);

        var sent = 0;
        foreach (var file in _fs.ListFiles(path))
        {
            try
            {
                _fs.SendToRecycleBin(file); // Papelera de Windows: recuperable
                sent++;
            }
            catch { /* un file bloqueado no impide vaciar el resto */ }
        }
        return new EmptyTrashDto(sent);
    }
}
