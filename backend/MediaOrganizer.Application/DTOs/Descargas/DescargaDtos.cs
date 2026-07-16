using MediaOrganizer.Application.DTOs.Items;

namespace MediaOrganizer.Application.DTOs.Descargas;

/// <summary>
/// v1.2 — PRD "Descarga directa". La clasificación viaja COMPLETA al
/// iniciar (RF-D01: el botón exige categoría antes de descargar); si la
/// descarga tiene éxito, el guardado es automático con estos datos.
/// </summary>
public record IniciarDescargaRequest(int ItemId, int CategoriaId, int? Estrellas, string? Descripcion);

/// <summary>Estado observable de la descarga en curso (el frontend lo consulta por polling).</summary>
/// <param name="Fase">"descargando" | "guardando" | "exito" | "error"</param>
public record EstadoDescargaDto(
    int ItemId,
    string Fase,
    double Porcentaje,
    string? Mensaje,
    string? Motivo,
    string? TipoError,
    MediaItemDto? Resultado);

/// <summary>Disponibilidad del motor (yt-dlp + ffmpeg) para habilitar/deshabilitar la UI.</summary>
public record MotorDescargaDto(bool Disponible, string? Mensaje);
