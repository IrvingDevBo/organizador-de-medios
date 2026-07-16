using MediaOrganizer.Domain.Enums;

namespace MediaOrganizer.Application.Common;

/// <summary>
/// Tabla única de formatos soportados (PRD 5.1 y 5.2).
/// Centralizarla evita duplicar listas de extensiones por el código
/// (principio DRY). También resuelve el tipo de un archivo por extensión.
/// </summary>
public static class SupportedFormats
{
    public static readonly HashSet<string> Videos = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".webm", ".mov" };

    public static readonly HashSet<string> Images = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    public static ItemType ResolveType(string nombreFile)
    {
        var ext = Path.GetExtension(nombreFile);
        if (Videos.Contains(ext)) return ItemType.Video;
        if (Images.Contains(ext)) return ItemType.Image;
        return ItemType.File; // no previsualizable, pero clasificable (PRD 8.4)
    }

    public static bool IsPreviewable(ItemType tipo) =>
        tipo is ItemType.Video or ItemType.Image or ItemType.Link;
}
