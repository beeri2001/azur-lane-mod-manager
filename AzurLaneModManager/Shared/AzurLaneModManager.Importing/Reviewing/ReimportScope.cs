namespace AzurLaneModManager.Importing.Reviewing;

/// <summary>
/// What importing a directory again replaces in a review: the mods and the issues at that directory or inside it, so also
/// the loose bundles next to a mod's variants.
/// </summary>
public sealed class ReimportScope
{
    /// <summary>
    /// Whether <paramref name="path"/> is <paramref name="directoryPath"/> or inside it.
    /// </summary>
    public bool Includes(string directoryPath, string path)
    {
        // A drive's root keeps its separator when trimmed.
        string directory = Path.TrimEndingDirectorySeparator(directoryPath);
        string prefix = Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;

        return string.Equals(Path.TrimEndingDirectorySeparator(path), directory, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
