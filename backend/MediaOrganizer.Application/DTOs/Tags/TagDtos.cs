namespace MediaOrganizer.Application.DTOs.Tags;

/// <summary>
/// v1.1 — Tag con su conteo de uso (RF-F07/RF-B08).
/// Name = forma normalizada (para armar búsquedas `#nombre`);
/// Display = forma que se muestra en pantalla.
/// </summary>
public record TagDto(string Name, string Display, int Count);
