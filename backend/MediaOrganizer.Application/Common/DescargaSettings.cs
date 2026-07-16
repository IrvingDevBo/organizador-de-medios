namespace MediaOrganizer.Application.Common;

/// <summary>
/// v1.2 — Options Pattern para el PRD "Descarga directa" (RF-D09):
/// timeout y tamaño máximo configurables, tope de calidad (pregunta abierta
/// resuelta: 1080p) y rutas del motor/temporales. Las rutas relativas se
/// resuelven a absolutas en Program.cs (solo el host conoce el content root).
/// </summary>
public class DescargaSettings
{
    public const string Seccion = "Descargas";

    /// <summary>Altura máxima del video a descargar (1080 = Full HD).</summary>
    public int CalidadMaxima { get; set; } = 1080;

    /// <summary>Tope de tamaño de descarga (PRD 4.5, sugerido 500 MB).</summary>
    public int TamanoMaxMB { get; set; } = 500;

    /// <summary>Si no hay progreso en N segundos, se aborta (PRD 4.5, sugerido 60).</summary>
    public int TimeoutSinProgresoSegundos { get; set; } = 60;

    /// <summary>Carpeta con yt-dlp.exe y ffmpeg.exe (decisión: dentro del proyecto, no en el sistema).</summary>
    public string RutaHerramientas { get; set; } = "..\\..\\tools";

    /// <summary>Área temporal de descargas (PRD 6.1); se limpia al arrancar.</summary>
    public string RutaTemporal { get; set; } = "descargas_tmp";

    // ─── v1.3: PRD "Fecha de publicación" ───

    /// <summary>Pausa entre links del lote de fechas, para no gatillar límites de plataforma (RF-FP06).</summary>
    public int ThrottleFechasMs { get; set; } = 1500;

    /// <summary>Timeout de la consulta de metadatos de un solo link.</summary>
    public int MetadatosTimeoutSegundos { get; set; } = 30;
}
