namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// CONCEPTO: puerto de salida (Clean Architecture) para el sistema de archivos.
/// QUÉ: todas las operaciones de disco que la app necesita, como contrato.
/// POR QUÉ: mover/escanear/borrar archivos es un "detalle de infraestructura".
/// Los servicios de Application orquestan la lógica (qué mover y cuándo)
/// sin tocar System.IO directamente, lo que permite testearlos con un fake.
/// </summary>
public interface IFileSystemService
{
    bool DirectoryExists(string path);
    void CreateDirectory(string path);
    bool FileExists(string path);

    /// <summary>
    /// Lista rutas absolutas de todos los archivos de una carpeta.
    /// v1.4 (RF-REC01): recorre TODOS los niveles de subcarpetas, no solo el
    /// primero — así los archivos anidados (por chat, por fecha, por unzip)
    /// dejan de ser invisibles para el escaneo.
    /// </summary>
    List<string> ListFiles(string folder);

    /// <summary>
    /// v1.4 (RF-REC03/REC04): tras mover un archivo, borra su carpeta de
    /// origen si quedó vacía y sigue subiendo por el árbol borrando vacías,
    /// SIN pasar nunca la raíz indicada y SIN tocar carpetas con contenido.
    /// </summary>
    void CleanEmptyFolders(string folder, string root);

    /// <summary>v1.4 (RF-DEL04): abre una CARPETA en el Explorador de Windows.</summary>
    void OpenFolderInExplorer(string path);

    /// <summary>v1.5 (RF-E09): lee un archivo de texto, o null si no existe (marcador de espacio).</summary>
    string? ReadTextIfExists(string path);

    /// <summary>v1.5 (RF-E09): escribe un archivo de texto (marcador de espacio).</summary>
    void WriteText(string path, string content);

    /// <summary>
    /// Mueve un archivo a la carpeta destino. Si ya existe uno con el mismo
    /// nombre, renombra con sufijo incremental "nombre (2).ext" — NUNCA
    /// sobrescribe (PRD 8.4). Devuelve la ruta final resultante.
    /// </summary>
    string MoveFile(string sourcePath, string targetFolder);

    /// <summary>
    /// v1.1 (PRD link→video): escribe un stream (archivo subido desde el
    /// navegador) directamente en la carpeta destino, con la misma regla de
    /// colisión de nombres que MoveFile (sufijo incremental, nunca
    /// sobrescribir). Devuelve la ruta final.
    /// </summary>
    Task<string> SaveStreamAsync(Stream content, string targetFolder, string fileName);

    /// <summary>
    /// v1.1: borra un archivo directamente (sin papelera). SOLO para revertir
    /// una copia que la propia app acaba de escribir y cuya transacción de BD
    /// falló — el original del usuario sigue intacto en su máquina.
    /// </summary>
    void DeleteFileDirect(string path);

    /// <summary>Renombra una carpeta (al renombrar una categoría, PRD 6.1).</summary>
    void RenameDirectory(string currentPath, string newPath);

    /// <summary>Elimina una carpeta solo si está vacía.</summary>
    void DeleteEmptyDirectory(string path);

    /// <summary>Envía un archivo a la PAPELERA de Windows (RF-13: nunca borrado permanente).</summary>
    void SendToRecycleBin(string path);

    /// <summary>Abre el explorador de Windows con el archivo seleccionado (RF-15).</summary>
    void OpenInExplorer(string path);
}
