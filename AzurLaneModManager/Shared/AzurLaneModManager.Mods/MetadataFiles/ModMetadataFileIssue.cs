namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// One problem a <see cref="ModMetadataFileReader"/> found, with the game path or the preview it is about, when it is
/// about one.
/// </summary>
public sealed class ModMetadataFileIssue
{
    public ModMetadataFileProblem Problem { get; }

    /// <summary>
    /// The game path, or the preview's file name, the problem is about; null for a problem of the file as a whole.
    /// </summary>
    public string? Path { get; }

    public ModMetadataFileIssue(ModMetadataFileProblem problem, string? path)
    {
        Problem = problem;
        Path = path;
    }
}
