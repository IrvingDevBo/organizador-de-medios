namespace MediaOrganizer.Application.DTOs.Configuracion;

/// <summary>
/// v1.4: + RutaParaEliminar — siempre viaja el valor EFECTIVO (el
/// configurado o el default {organizado}\_Para eliminar), para que la UI
/// muestre dónde caerán los descartes sin repetir la lógica del default.
/// </summary>
public record ConfiguracionDto(
    string RutaInbox,
    string RutaOrganizado,
    bool Configurado,
    string RutaParaEliminar);

/// <summary>
/// RutaParaEliminar opcional: vacío/null = usar el default derivado.
/// v1.5: ConfirmarCarpetasDeOtroEspacio — si una carpeta pertenece a otro
/// espacio la app advierte (409); reenviar con true = "continuar de todos
/// modos" (decisión del PRD de espacios, RF-E09).
/// </summary>
public record GuardarConfiguracionRequest(
    string RutaInbox,
    string RutaOrganizado,
    string? RutaParaEliminar = null,
    bool ConfirmarCarpetasDeOtroEspacio = false);
