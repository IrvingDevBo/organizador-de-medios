namespace MediaOrganizer.Application.DTOs.Items;

/// <summary>
/// DTO de lectura de un item. Nótese que Tipo y Estado viajan como string
/// (más legibles para el frontend que números de enum) y que agregamos
/// campos calculados que la entidad no tiene: Previsualizable y Extension.
/// Esa es exactamente la función de un DTO: modelar la VISTA de los datos.
///
/// v1.1: se agregan Descripcion, Etiquetas (formas display, extraídas de la
/// descripción) y UrlOrigen (URL original de un video convertido de link).
/// </summary>
public record MediaItemDto(
    int Id,
    string Tipo,
    string Nombre,
    string? RutaActual,
    string? Url,
    int? CategoriaId,
    string? CategoriaNombre,
    int? Estrellas,
    string Estado,
    DateTime FechaIngreso,
    DateTime? FechaClasificacion,
    bool Previsualizable,
    string? Extension,
    string? Descripcion,
    List<string> Etiquetas,
    string? UrlOrigen,
    // v1.3: fecha de publicación original + si ya se consultó
    DateTime? FechaPublicacion,
    bool FechaPublicacionConsultada);

/// <summary>
/// Petición para clasificar o reclasificar (RF-05, RF-12).
/// v1.1: + Descripcion opcional (PRD formato híbrido) — con valor por
/// defecto null para que los clientes existentes sigan funcionando igual.
/// </summary>
public record ClasificarRequest(int CategoriaId, int? Estrellas, string? Descripcion = null);

public record EstrellasRequest(int? Estrellas);

/// <summary>v1.1 — Editar la descripción desde la biblioteca (RF-F06).</summary>
public record ActualizarDescripcionRequest(string? Descripcion);
