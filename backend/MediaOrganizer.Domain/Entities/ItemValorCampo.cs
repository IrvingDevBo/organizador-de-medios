namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// FASE 2 (RF-F09): el valor que un item le da a un campo de su categoría
/// (ej. item "salteñas.mp4" → campo "tiempo de preparación" → "40 min").
/// Sin uso todavía; solo esquema anticipado. Ver CampoCategoria.
/// </summary>
public class ItemValorCampo
{
    public int ItemId { get; set; }
    public MediaItem Item { get; set; } = null!;

    public int CampoId { get; set; }
    public CampoCategoria Campo { get; set; } = null!;

    public string Valor { get; set; } = string.Empty;
}
