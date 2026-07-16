namespace MediaOrganizer.Application.DTOs.Espacios;

/// <summary>v1.5 — PRD "Espacios de trabajo".</summary>
public record EspacioDto(string Nombre, string Archivo, bool EsActivo);

public record EspaciosInfoDto(string Activo, List<EspacioDto> Espacios);

public record CrearEspacioRequest(string Nombre);

public record ActivarEspacioRequest(string Nombre);

public record RenombrarEspacioRequest(string NuevoNombre);
