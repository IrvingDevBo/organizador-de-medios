namespace MediaOrganizer.Domain.Enums;

/// <summary>
/// Ciclo de vida de un elemento según el PRD (esquema de datos, sección 10.1):
/// Inbox → (Pendiente, solo links) → Clasificado, o Faltante si el archivo
/// desapareció del disco por fuera de la app (RF-16).
/// </summary>
public enum EstadoItem
{
    Inbox = 1,
    Pendiente = 2,
    Clasificado = 3,
    Faltante = 4
}
