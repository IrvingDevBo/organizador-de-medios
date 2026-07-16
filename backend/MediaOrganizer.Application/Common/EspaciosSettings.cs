namespace MediaOrganizer.Application.Common;

/// <summary>
/// v1.5 — Options del PRD "Espacios de trabajo". Las rutas relativas se
/// resuelven a absolutas en Program.cs (patrón de DescargaSettings).
/// ConexionSeed: la cadena de appsettings.json, usada UNA sola vez para
/// crear el registro con el espacio "Personal" (compatibilidad total).
/// </summary>
public class EspaciosSettings
{
    public const string Seccion = "Espacios";

    /// <summary>Archivo de registro de espacios (nombre + BD de cada uno, y el activo).</summary>
    public string RutaRegistro { get; set; } = "espacios.json";

    /// <summary>Carpeta donde se crean las BDs de espacios nuevos.</summary>
    public string CarpetaBds { get; set; } = "espacios";

    /// <summary>Cadena de conexión original de appsettings (semilla del espacio "Personal").</summary>
    public string ConexionSeed { get; set; } = string.Empty;
}
