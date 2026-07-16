using MediaOrganizer.Domain.Enums;

namespace MediaOrganizer.Application.Common;

/// <summary>
/// Tabla única de formatos soportados (PRD 5.1 y 5.2).
/// Centralizarla evita duplicar listas de extensiones por el código
/// (principio DRY). También resuelve el tipo de un archivo por extensión.
/// </summary>
public static class FormatosSoportados
{
    public static readonly HashSet<string> Videos = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".webm", ".mov" };

    public static readonly HashSet<string> Imagenes = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    public static TipoItem ResolverTipo(string nombreArchivo)
    {
        var ext = Path.GetExtension(nombreArchivo);
        if (Videos.Contains(ext)) return TipoItem.Video;
        if (Imagenes.Contains(ext)) return TipoItem.Imagen;
        return TipoItem.Archivo; // no previsualizable, pero clasificable (PRD 8.4)
    }

    public static bool EsPrevisualizable(TipoItem tipo) =>
        tipo is TipoItem.Video or TipoItem.Imagen or TipoItem.Link;
}
