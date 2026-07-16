namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// Tag (hashtag) extraída de las descripciones (PRD formato híbrido).
/// Son GLOBALES (compartidas entre categorías), según la propuesta aceptada
/// de la pregunta abierta 2 de ese PRD.
/// - Name: forma NORMALIZADA (minúsculas, sin acentos) usada para el
///   matching: "#Rápido" y "#rapido" son la misma etiqueta (RF-F05).
/// - Display: la forma como se escribió la primera vez, que es la que se
///   muestra en la interfaz.
/// </summary>
public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;

    public ICollection<ItemTag> ItemTags { get; set; } = new List<ItemTag>();
}
