namespace MediaOrganizer.Domain.Enums;

/// <summary>
/// Ciclo de vida de un elemento según el PRD (esquema de datos, sección 10.1):
/// Inbox → (Pendiente, solo links) → Clasificado, o Faltante si el archivo
/// desapareció del disco por fuera de la app (RF-16).
/// </summary>
public enum ItemStatus
{
    Inbox = 1,
    Pending = 2,
    Classified = 3,
    Missing = 4
}
