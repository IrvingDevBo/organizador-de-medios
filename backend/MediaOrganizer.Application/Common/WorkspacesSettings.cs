namespace MediaOrganizer.Application.Common;

/// <summary>
/// v1.5 — Options del PRD "Workspaces de trabajo". Las rutas relativas se
/// resuelven a absolutas en Program.cs (patrón de DownloadSettings).
/// SeedConnection: la cadena de appsettings.json, usada UNA sola vez para
/// crear el registro con el espacio "Personal" (compatibilidad total).
/// </summary>
public class WorkspacesSettings
{
    public const string Section = "Workspaces";

    /// <summary>File de registro de espacios (nombre + BD de cada uno, y el activo).</summary>
    public string RegistryPath { get; set; } = "espacios.json";

    /// <summary>Folder donde se crean las BDs de espacios nuevos.</summary>
    public string DbFolder { get; set; } = "espacios";

    /// <summary>Cadena de conexión original de appsettings (semilla del espacio "Personal").</summary>
    public string SeedConnection { get; set; } = string.Empty;
}
