using System.Diagnostics;
using MediaOrganizer.Application.Interfaces;
using Microsoft.VisualBasic.FileIO;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// Implementación real de IFileSystemService sobre System.IO.
/// Es el ÚNICO lugar del backend que toca el disco (aparte de EF con su .db):
/// si mañana cambia una regla de archivos, se cambia aquí y nada más
/// (Single Responsibility).
/// </summary>
public class FileSystemService : IFileSystemService
{
    public bool DirectorioExiste(string ruta) => Directory.Exists(ruta);

    public void CrearDirectorio(string ruta) => Directory.CreateDirectory(ruta);

    public bool ArchivoExiste(string ruta) => File.Exists(ruta);

    public List<string> ListarArchivos(string carpeta) =>
        // EnumerateFiles es perezoso (lazy): no carga todo en memoria de golpe,
        // importante para inboxes grandes (~2000 archivos, PRD sección 9).
        // v1.4 (RF-REC01): AllDirectories = recorre subcarpetas a cualquier nivel.
        Directory.EnumerateFiles(carpeta, "*", System.IO.SearchOption.AllDirectories).ToList();

    /// <summary>
    /// v1.4 (RF-REC03/REC04): borra carpetas vacías subiendo desde "carpeta"
    /// hacia "raiz" (exclusive). Directory.Delete sin recursive lanza si la
    /// carpeta tiene contenido — doble seguro sobre la verificación previa.
    /// </summary>
    public void LimpiarCarpetasVacias(string carpeta, string raiz)
    {
        var raizFull = Path.GetFullPath(raiz).TrimEnd(Path.DirectorySeparatorChar);
        var actual = Path.GetFullPath(carpeta).TrimEnd(Path.DirectorySeparatorChar);

        while (!string.Equals(actual, raizFull, StringComparison.OrdinalIgnoreCase) &&
               actual.StartsWith(raizFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
               Directory.Exists(actual) &&
               !Directory.EnumerateFileSystemEntries(actual).Any())
        {
            Directory.Delete(actual, recursive: false);
            actual = Path.GetDirectoryName(actual)!;
        }
    }

    public void AbrirCarpetaEnExplorador(string ruta) =>
        Process.Start("explorer.exe", $"\"{ruta}\"");

    public string? LeerTextoSiExiste(string ruta) =>
        File.Exists(ruta) ? File.ReadAllText(ruta).Trim() : null;

    public void EscribirTexto(string ruta, string contenido) =>
        File.WriteAllText(ruta, contenido);

    public string MoverArchivo(string rutaOrigen, string carpetaDestino)
    {
        var destino = RutaSinColision(carpetaDestino, Path.GetFileName(rutaOrigen));
        File.Move(rutaOrigen, destino);
        return destino;
    }

    /// <summary>
    /// v1.1 (PRD link→video): escribe el archivo subido por el navegador
    /// directamente en la carpeta de la categoría, con la MISMA regla de
    /// colisión que MoverArchivo (helper compartido = una sola fuente de
    /// verdad para la regla "nunca sobrescribir").
    /// </summary>
    public async Task<string> GuardarStreamAsync(Stream contenido, string carpetaDestino, string nombreArchivo)
    {
        var destino = RutaSinColision(carpetaDestino, Path.GetFileName(nombreArchivo));

        // FileStream con useAsync: escritura asíncrona real en disco
        await using var salida = new FileStream(destino, FileMode.CreateNew, FileAccess.Write,
            FileShare.None, bufferSize: 81920, useAsync: true);
        await contenido.CopyToAsync(salida);

        return destino;
    }

    public void EliminarArchivoDirecto(string ruta) => File.Delete(ruta);

    /// <summary>Colisión de nombres (PRD 8.4): sufijo incremental, NUNCA sobrescribir.</summary>
    private static string RutaSinColision(string carpetaDestino, string nombreArchivo)
    {
        var nombre = Path.GetFileNameWithoutExtension(nombreArchivo);
        var extension = Path.GetExtension(nombreArchivo);

        var destino = Path.Combine(carpetaDestino, nombre + extension);
        var contador = 2;
        while (File.Exists(destino))
        {
            destino = Path.Combine(carpetaDestino, $"{nombre} ({contador}){extension}");
            contador++;
        }
        return destino;
    }

    public void RenombrarDirectorio(string rutaActual, string rutaNueva) =>
        Directory.Move(rutaActual, rutaNueva);

    public void EliminarDirectorioVacio(string ruta)
    {
        // Directory.Delete sin "recursive" lanza IOException si no está vacía:
        // red de seguridad extra sobre la regla de negocio.
        Directory.Delete(ruta, recursive: false);
    }

    public void EnviarAPapelera(string ruta)
    {
        // CONCEPTO/TECNOLOGÍA: Microsoft.VisualBasic.FileIO.FileSystem.
        // QUÉ: API oficial de .NET (viene del mundo VB pero es C# válido)
        // que expone la operación "enviar a papelera" del shell de Windows.
        // POR QUÉ: File.Delete borra PERMANENTEMENTE; el PRD exige que
        // eliminar = papelera del sistema (RF-13 y sección 9, seguridad de
        // datos). Es la única API administrada del framework que lo hace
        // sin P/Invoke manual.
        FileSystem.DeleteFile(ruta, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
    }

    public void AbrirEnExplorador(string ruta)
    {
        // /select abre el Explorador con el archivo resaltado (RF-15)
        Process.Start("explorer.exe", $"/select,\"{ruta}\"");
    }
}
