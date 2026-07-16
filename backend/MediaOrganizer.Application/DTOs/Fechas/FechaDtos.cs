using MediaOrganizer.Application.DTOs.Items;

namespace MediaOrganizer.Application.DTOs.Fechas;

/// <summary>v1.3 — resultado de obtener la fecha de UN link (RF-FP04).</summary>
/// <param name="Estado">"obtenida" | "sin_fecha" | "fallo"</param>
public record ResultadoFechaDto(MediaItemDto Item, string Estado);

/// <summary>
/// v1.3 — estado observable del lote de actualización (RF-FP05), que el
/// frontend consulta por polling. Mismo patrón que la descarga directa.
/// </summary>
/// <param name="Fase">"procesando" | "completado" | "cancelado"</param>
public record EstadoActualizacionFechasDto(
    string Fase,
    int Total,
    int Procesados,
    int ConFecha,
    int SinFecha,
    int Fallidos,
    string? Mensaje);
