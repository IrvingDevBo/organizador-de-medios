namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// Etiqueta (hashtag) extraída de las descripciones (PRD formato híbrido).
/// Son GLOBALES (compartidas entre categorías), según la propuesta aceptada
/// de la pregunta abierta 2 de ese PRD.
/// - Nombre: forma NORMALIZADA (minúsculas, sin acentos) usada para el
///   matching: "#Rápido" y "#rapido" son la misma etiqueta (RF-F05).
/// - Display: la forma como se escribió la primera vez, que es la que se
///   muestra en la interfaz.
/// </summary>
public class Etiqueta
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;

    public ICollection<ItemEtiqueta> ItemEtiquetas { get; set; } = new List<ItemEtiqueta>();
}
