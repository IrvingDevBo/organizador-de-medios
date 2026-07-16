namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// FASE 2 (RF-F09): el valor que un item le da a un campo de su categoría
/// (ej. item "salteñas.mp4" → campo "tiempo de preparación" → "40 min").
/// Sin uso todavía; solo esquema anticipado. Ver CategoryField.
/// </summary>
public class ItemFieldValue
{
    public int ItemId { get; set; }
    public MediaItem Item { get; set; } = null!;

    public int FieldId { get; set; }
    public CategoryField Field { get; set; } = null!;

    public string Value { get; set; } = string.Empty;
}
