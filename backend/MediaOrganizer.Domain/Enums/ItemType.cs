namespace MediaOrganizer.Domain.Enums;

/// <summary>
/// CONCEPTO: Enum como "tipo cerrado" del dominio.
/// POR QUÉ: el PRD define exactamente 3 tipos de contenido (sección 5).
/// Usar un enum en lugar de strings evita valores inválidos en compilación
/// (type safety). "File" (antes "Archivo") cubre el caso borde de formatos no soportados
/// (PRD 8.4: se listan como no previsualizables pero se pueden clasificar).
/// </summary>
public enum ItemType
{
    Video = 1,
    Image = 2,
    Link = 3,
    File = 4 // formato no soportado: clasificable pero sin previsualización
}
