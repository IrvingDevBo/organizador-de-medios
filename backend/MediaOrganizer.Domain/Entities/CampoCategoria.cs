namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// FASE 2 del PRD de formato híbrido (RF-F09): campos estructurados
/// opcionales por categoría (ej. Cocina → "tiempo de preparación").
/// El esquema se crea AHORA para no tener que migrar datos después,
/// pero NO tiene interfaz ni lógica todavía — es intencional, así lo
/// pide el PRD ("se especifican aquí como fase 2, pero no se construyen aún").
/// </summary>
public class CampoCategoria
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;
    public string Nombre { get; set; } = string.Empty;
}
