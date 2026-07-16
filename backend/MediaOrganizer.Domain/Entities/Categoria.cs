namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// Categoría definida por el usuario (PRD 6.1). Cada categoría corresponde
/// a UNA carpeta física dentro de la ruta organizada; "Carpeta" guarda esa
/// ruta absoluta. La colección Items es una propiedad de navegación de EF
/// (relación 1:N) que permite, por ejemplo, impedir eliminar categorías
/// con contenido (regla del PRD 6.1).
/// </summary>
public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Carpeta { get; set; } = string.Empty;

    /// <summary>
    /// v1.8 (PRD categorías-iconos): emoji para identificar la categoría de
    /// un vistazo en los botones del panel de clasificar. Null = sin icono
    /// (la UI usa un 📁 genérico).
    /// </summary>
    public string? Icono { get; set; }

    // Propiedad de navegación: EF Core la usa para la relación 1:N
    public ICollection<MediaItem> Items { get; set; } = new List<MediaItem>();
}
