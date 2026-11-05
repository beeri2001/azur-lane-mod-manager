using AzurLaneModManager.AzurLaneFiles;

namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// Finds the files to add to a mod in what the user dropped or chose on its details page: a file is itself; a directory
/// gives every file below it that is in a game directory (a mod's directory, or a game directory itself), so what lies
/// around the game directories (a preview, a note) is left out.
/// </summary>
public sealed class AddedFileFinder
{
    /// <summary>
    /// The files in <paramref name="paths"/>, in their order; a path that is neither a file nor a directory gives none.
    /// </summary>
    /// <exception cref="IOException">A directory could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">A directory may not be read.</exception>
    public IReadOnlyList<string> FindFiles(IReadOnlyList<string> paths)
    {
        List<string> files = [];
        foreach (string path in paths)
        {
            if (File.Exists(path))
                files.Add(path);
            else if (Directory.Exists(path))
                files.AddRange(FindFilesInGameDirectories(path));
        }

        return files;
    }

    private static List<string> FindFilesInGameDirectories(string directoryPath)
    {
        IEnumerable<string> query =
            from filePath in Directory.EnumerateFiles(directoryPath, "*", SearchOption.AllDirectories)
            let parentDirectoryName = Path.GetFileName(Path.GetDirectoryName(filePath)) ?? string.Empty
            where KnownGameDirectories.FindGameDirectoryPrefix(parentDirectoryName) is not null
            orderby filePath
            select filePath;

        return query.ToList();
    }
}
