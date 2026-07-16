using MediaOrganizer.Application.DTOs.Items;

namespace MediaOrganizer.Application.DTOs.Dates;

/// <summary>v1.3 — resultado de obtener la fecha de UN link (RF-FP04).</summary>
/// <param name="Status">"fetched" | "no_date" | "failed"</param>
public record PublishedDateResultDto(MediaItemDto Item, string Status);

/// <summary>
/// v1.3 — estado observable del lote de actualización (RF-FP05), que el
/// frontend consulta por polling. Mismo patrón que la descarga directa.
/// </summary>
/// <param name="Phase">"processing" | "completed" | "cancelled"</param>
public record DatesUpdateStatusDto(
    string Phase,
    int Total,
    int Processed,
    int WithDate,
    int WithoutDate,
    int Failed,
    string? Message);
