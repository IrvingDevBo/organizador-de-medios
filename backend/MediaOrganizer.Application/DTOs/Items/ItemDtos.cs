namespace MediaOrganizer.Application.DTOs.Items;

/// <summary>
/// DTO de lectura de un item. Nótese que Tipo y Status viajan como string
/// (más legibles para el frontend que números de enum) y que agregamos
/// campos calculados que la entidad no tiene: Previsualizable y Extension.
/// Esa es exactamente la función de un DTO: modelar la VISTA de los datos.
///
/// v1.1: se agregan Description, Tags (formas display, extraídas de la
/// descripción) y SourceUrl (URL original de un video convertido de link).
/// </summary>
public record MediaItemDto(
    int Id,
    string Tipo,
    string Name,
    string? CurrentPath,
    string? Url,
    int? CategoryId,
    string? CategoryName,
    int? Stars,
    string Status,
    DateTime AddedAt,
    DateTime? ClassifiedAt,
    bool Previsualizable,
    string? Extension,
    string? Description,
    List<string> Tags,
    string? SourceUrl,
    // v1.3: fecha de publicación original + si ya se consultó
    DateTime? PublishedAt,
    bool PublishedAtChecked);

/// <summary>
/// Petición para clasificar o reclasificar (RF-05, RF-12).
/// v1.1: + Description opcional (PRD formato híbrido) — con valor por
/// defecto null para que los clientes existentes sigan funcionando igual.
/// </summary>
public record ClassifyRequest(int CategoryId, int? Stars, string? Description = null);

public record StarsRequest(int? Stars);

/// <summary>v1.1 — Editar la descripción desde la biblioteca (RF-F06).</summary>
public record UpdateDescriptionRequest(string? Description);
