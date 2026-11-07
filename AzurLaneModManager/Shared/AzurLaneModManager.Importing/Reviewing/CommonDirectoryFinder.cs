namespace AzurLaneModManager.Importing.Reviewing;

/// <summary>
/// Finds the directory that holds several chosen directories and files, which a review of them all is named after and shows its paths within.
/// </summary>
public sealed class CommonDirectoryFinder
{
    /// <summary>
    /// The deepest directory that holds each of <paramref name="paths"/> (never one of them itself), written as in the first of them; null when there is none, as
    ///  for paths on different drives.
    /// Letter case does not count, as on Windows.
    /// </summary>
    /// <param name="paths">One or more full paths.</param>
    public string? Find(IReadOnlyList<string> paths)
    {
        string? commonDirectory = GetParentDirectory(paths[0]);

        foreach (string path in paths.Skip(1))
        {
            string? parentDirectory = GetParentDirectory(path);
            while (commonDirectory is not null && (parentDirectory is null || !IsSameOrInside(parentDirectory, commonDirectory)))
                commonDirectory = Path.GetDirectoryName(commonDirectory);
        }

        return commonDirectory;
    }

    private static string? GetParentDirectory(string path) =>
        Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path));

    // A drive's root keeps its separator when trimmed.
    private static bool IsSameOrInside(string path, string directoryPath)
    {
        string prefix = Path.EndsInDirectorySeparator(directoryPath) ? directoryPath : directoryPath + Path.DirectorySeparatorChar;

        return string.Equals(path, directoryPath, StringComparison.OrdinalIgnoreCase) || path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
