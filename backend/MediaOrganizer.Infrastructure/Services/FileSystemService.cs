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
    public bool DirectoryExists(string path) => Directory.Exists(path);

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public bool FileExists(string path) => File.Exists(path);

    public List<string> ListFiles(string folder) =>
        // EnumerateFiles es perezoso (lazy): no carga todo en memoria de golpe,
        // importante para inboxes grandes (~2000 archivos, PRD sección 9).
        // v1.4 (RF-REC01): AllDirectories = recorre subcarpetas a cualquier nivel.
        Directory.EnumerateFiles(folder, "*", System.IO.SearchOption.AllDirectories).ToList();

    /// <summary>
    /// v1.4 (RF-REC03/REC04): borra carpetas vacías subiendo desde "carpeta"
    /// hacia la raíz (exclusive). Directory.Delete sin recursive lanza si la
    /// carpeta tiene contenido — doble seguro sobre la verificación previa.
    /// </summary>
    public void CleanEmptyFolders(string folder, string root)
    {
        var rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        var current = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);

        while (!string.Equals(current, rootFull, StringComparison.OrdinalIgnoreCase) &&
               current.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
               Directory.Exists(current) &&
               !Directory.EnumerateFileSystemEntries(current).Any())
        {
            Directory.Delete(current, recursive: false);
            current = Path.GetDirectoryName(current)!;
        }
    }

    public void OpenFolderInExplorer(string path) =>
        Process.Start("explorer.exe", $"\"{path}\"");

    public string? ReadTextIfExists(string path) =>
        File.Exists(path) ? File.ReadAllText(path).Trim() : null;

    public void WriteText(string path, string content) =>
        File.WriteAllText(path, content);

    public string MoveFile(string sourcePath, string targetFolder)
    {
        var target = PathWithoutCollision(targetFolder, Path.GetFileName(sourcePath));
        File.Move(sourcePath, target);
        return target;
    }

    /// <summary>
    /// v1.1 (PRD link→video): escribe el archivo subido por el navegador
    /// directamente en la carpeta de la categoría, con la MISMA regla de
    /// colisión que MoveFile (helper compartido = una sola fuente de
    /// verdad para la regla "nunca sobrescribir").
    /// </summary>
    public async Task<string> SaveStreamAsync(Stream content, string targetFolder, string fileName)
    {
        var target = PathWithoutCollision(targetFolder, Path.GetFileName(fileName));

        // FileStream con useAsync: escritura asíncrona real en disco
        await using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write,
            FileShare.None, bufferSize: 81920, useAsync: true);
        await content.CopyToAsync(output);

        return target;
    }

    public void DeleteFileDirect(string path) => File.Delete(path);

    /// <summary>Colisión de nombres (PRD 8.4): sufijo incremental, NUNCA sobrescribir.</summary>
    private static string PathWithoutCollision(string targetFolder, string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);

        var target = Path.Combine(targetFolder, name + extension);
        var counter = 2;
        while (File.Exists(target))
        {
            target = Path.Combine(targetFolder, $"{name} ({counter}){extension}");
            counter++;
        }
        return target;
    }

    public void RenameDirectory(string currentPath, string newPath) =>
        Directory.Move(currentPath, newPath);

    public void DeleteEmptyDirectory(string path)
    {
        // Directory.Delete sin "recursive" lanza IOException si no está vacía:
        // red de seguridad extra sobre la regla de negocio.
        Directory.Delete(path, recursive: false);
    }

    public void SendToRecycleBin(string path)
    {
        // CONCEPTO/TECNOLOGÍA: Microsoft.VisualBasic.FileIO.FileSystem.
        // QUÉ: API oficial de .NET (viene del mundo VB pero es C# válido)
        // que expone la operación "enviar a papelera" del shell de Windows.
        // POR QUÉ: File.Delete borra PERMANENTEMENTE; el PRD exige que
        // eliminar = papelera del sistema (RF-13 y sección 9, seguridad de
        // datos). Es la única API administrada del framework que lo hace
        // sin P/Invoke manual.
        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
    }

    public void OpenInExplorer(string path)
    {
        // /select abre el Explorador con el archivo resaltado (RF-15)
        Process.Start("explorer.exe", $"/select,\"{path}\"");
    }
}
