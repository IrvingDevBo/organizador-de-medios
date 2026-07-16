namespace MediaOrganizer.Application.DTOs.Settings;

/// <summary>
/// v1.4: + ToDeletePath — siempre viaja el valor EFECTIVO (el
/// configurado o el default {organizado}\_Para eliminar), para que la UI
/// muestre dónde caerán los descartes sin repetir la lógica del default.
/// </summary>
public record SettingsDto(
    string InboxPath,
    string OrganizedPath,
    bool Configurado,
    string ToDeletePath);

/// <summary>
/// ToDeletePath opcional: vacío/null = usar el default derivado.
/// v1.5: ConfirmFoldersFromOtherWorkspace — si una carpeta pertenece a otro
/// espacio la app advierte (409); reenviar con true = "continuar de todos
/// modos" (decisión del PRD de espacios, RF-E09).
/// </summary>
public record SaveSettingsRequest(
    string InboxPath,
    string OrganizedPath,
    string? ToDeletePath = null,
    bool ConfirmFoldersFromOtherWorkspace = false);
