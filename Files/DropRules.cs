using System.IO;

namespace SocRcManager.Files;

/// <summary>
/// Reglas de soltar en un panel, sin interfaz: que se lleva cuando llegan rutas de Windows (del
/// Explorador o del escritorio) y a que carpeta va lo que se suelta.
/// </summary>
public static class DropRules
{
    /// <summary>
    /// Las rutas que suelta el Explorador, como entradas de este PC: ficheros con su tamaño y fecha,
    /// carpetas (lo de dentro lo recorre luego la transferencia). Se saltan las que ya no existen,
    /// las repetidas y las raices de unidad (subir un disco entero no es soltar ficheros).
    /// </summary>
    public static IReadOnlyList<FileEntry> FromWindowsPaths(IEnumerable<string>? paths)
    {
        var entries = new List<FileEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in paths ?? [])
        {
            if (string.IsNullOrWhiteSpace(raw))
                continue;
            string full;
            try { full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(raw)); }
            catch (Exception) { continue; }   // ruta mal formada
            if (Path.GetPathRoot(full) is { } root && Path.TrimEndingDirectorySeparator(root).Equals(full, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!seen.Add(full))
                continue;
            if (Directory.Exists(full))
            {
                var dir = new DirectoryInfo(full);
                entries.Add(new FileEntry(dir.Name, dir.FullName, true, 0, dir.LastWriteTime));
            }
            else if (File.Exists(full))
            {
                var file = new FileInfo(full);
                entries.Add(new FileEntry(file.Name, file.FullName, false, file.Length, file.LastWriteTime));
            }
        }
        return entries;
    }

    /// <summary>
    /// A donde va lo soltado: dentro de la carpeta sobre la que se suelta o, en un hueco o sobre un
    /// fichero, a la carpeta que enseña el panel. En «Este equipo» (ruta vacia) no se puede: null.
    /// </summary>
    public static string? TargetDirectory(FileEntry? over, string currentPath) =>
        currentPath.Length == 0 ? null
        : over is { IsDirectory: true } ? over.FullPath
        : currentPath;
}
