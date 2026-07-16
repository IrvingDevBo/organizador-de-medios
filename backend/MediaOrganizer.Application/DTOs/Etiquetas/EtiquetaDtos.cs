namespace MediaOrganizer.Application.DTOs.Etiquetas;

/// <summary>
/// v1.1 — Etiqueta con su conteo de uso (RF-F07/RF-B08).
/// Nombre = forma normalizada (para armar búsquedas `#nombre`);
/// Display = forma que se muestra en pantalla.
/// </summary>
public record EtiquetaDto(string Nombre, string Display, int Conteo);
