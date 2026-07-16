namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// v1.5 — Puerto del REGISTRO de espacios de trabajo (PRD espacios, RF-E01).
/// QUÉ: administra espacios.json — la lista {nombre → archivo .db} y cuál
/// está activo — y expone la cadena de conexión del activo, que el
/// DbContext resuelve EN CADA PETICIÓN (conexión dinámica).
/// POR QUÉ es un puerto: Application decide cuándo activar/crear;
/// el detalle de persistir un JSON en disco vive en Infrastructure.
/// Solo operaciones de registro: migrar la BD o verificar operaciones en
/// curso es responsabilidad del orquestador (EspaciosService).
/// </summary>
public interface IEspacioRegistro
{
    string NombreActivo { get; }

    /// <summary>Cadena de conexión de la BD del espacio activo (ruta absoluta).</summary>
    string ConnectionStringActual { get; }

    IReadOnlyList<EspacioInfo> Listar();

    void Activar(string nombre);

    /// <summary>Registra un espacio nuevo (deriva el archivo .db del nombre). No lo activa.</summary>
    EspacioInfo Crear(string nombre);

    void Renombrar(string nombre, string nuevoNombre);

    /// <summary>Quita el espacio de la lista SIN tocar su .db (RF-E11). No permite quitar el activo.</summary>
    void Quitar(string nombre);
}

public record EspacioInfo(string Nombre, string Archivo);
