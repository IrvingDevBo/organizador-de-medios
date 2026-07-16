namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// Configuración de rutas (RF-01), editable desde la UI y persistida en BD.
/// Se modela como una fila única (singleton de datos): la app solo necesita
/// un par inbox/organizado.
/// </summary>
public class Configuracion
{
    public int Id { get; set; }
    public string RutaInbox { get; set; } = string.Empty;
    public string RutaOrganizado { get; set; } = string.Empty;

    /// <summary>
    /// v1.4 (PRD inbox recursivo + papelera propia, RF-DEL02): carpeta
    /// "Para eliminar" donde se mueven los archivos descartados para que el
    /// usuario los borre manualmente. Null = usar el default derivado
    /// ({RutaOrganizado}\_Para eliminar).
    /// </summary>
    public string? RutaParaEliminar { get; set; }
}
