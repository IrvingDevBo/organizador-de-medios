namespace MediaOrganizer.Application.DTOs.Categories;

/// <summary>v1.8: + Icon (emoji opcional de la categoría).</summary>
public record CategoryDto(int Id, string Name, string Folder, int ItemCount, string? Icon);

/// <summary>Icon opcional al crear (default null = sin icono).</summary>
public record CreateCategoryRequest(string Name, string? Icon = null);

/// <summary>
/// PUT de categoría: edita nombre e icono a la vez (el frontend siempre
/// envía ambos). Icon null = quitar el icono.
/// </summary>
public record UpdateCategoryRequest(string Name, string? Icon = null);
