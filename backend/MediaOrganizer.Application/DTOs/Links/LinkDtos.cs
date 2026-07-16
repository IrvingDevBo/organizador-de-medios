namespace MediaOrganizer.Application.DTOs.Links;

/// <summary>
/// Texto libre del cual extraer URLs (RF-09): puede ser una URL pegada,
/// varias líneas, o el contenido completo de un export .txt de WhatsApp.
/// La extracción con regex ocurre en LinkService.
/// </summary>
public record IngresarLinksRequest(string Texto);

/// <summary>
/// v1.2 (PRD duplicados, RF-DUP03/DUP08): el resumen ahora desglosa los
/// omitidos — cuántos ya estaban sin clasificar y cuántos ya clasificados —
/// y devuelve la lista detallada para el panel expandible, con el id del
/// elemento cuando ya está en la biblioteca (para el enlace directo).
/// Nota de compatibilidad: se conserva el campo Duplicados (= total de
/// omitidos) que usaba la v1.0/1.1.
/// </summary>
public record IngresarLinksResponse(
    int Agregados,
    int Duplicados,
    List<string> Urls,
    int OmitidosSinClasificar,
    int OmitidosClasificados,
    List<LinkOmitidoDto> Omitidos);

/// <summary>Un link omitido por duplicado: dónde está el original.</summary>
/// <param name="Motivo">"inbox" | "pendiente" | "clasificado"</param>
public record LinkOmitidoDto(string Url, string Motivo, int ItemId);

/// <summary>v1.2 (RF-DUP05/06): conteo previo y resultado de la limpieza.</summary>
public record DuplicadosPreviewDto(int Grupos, int AEliminar);

public record LimpiezaDuplicadosDto(int Grupos, int Eliminados, int DatosTrasladados);
