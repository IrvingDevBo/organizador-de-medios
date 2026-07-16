namespace MediaOrganizer.Application.DTOs.Categorias;

/// <summary>v1.8: + Icono (emoji opcional de la categoría).</summary>
public record CategoriaDto(int Id, string Nombre, string Carpeta, int CantidadItems, string? Icono);

/// <summary>Icono opcional al crear (default null = sin icono).</summary>
public record CrearCategoriaRequest(string Nombre, string? Icono = null);

/// <summary>
/// PUT de categoría: edita nombre e icono a la vez (el frontend siempre
/// envía ambos). Icono null = quitar el icono.
/// </summary>
public record RenombrarCategoriaRequest(string Nombre, string? Icono = null);
