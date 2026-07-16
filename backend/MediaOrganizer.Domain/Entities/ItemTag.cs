namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// CONCEPTO: entidad de unión para una relación MUCHOS-A-MUCHOS.
/// QUÉ: un item puede tener varias etiquetas y una etiqueta pertenece a
/// varios items; esta tabla intermedia (item_etiquetas en el PRD) guarda
/// cada par. Su clave primaria es COMPUESTA (ItemId + TagId): el mismo
/// par no puede repetirse.
/// POR QUÉ explícita y no la relación implícita de EF: ver la tabla de
/// unión "a la cara" hace más claro el modelo (fin educativo) y deja sitio
/// para agregarle columnas después (ej. fecha de etiquetado).
/// </summary>
public class ItemTag
{
    public int ItemId { get; set; }
    public MediaItem Item { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
