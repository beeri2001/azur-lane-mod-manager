using AzurLaneModManager.Importing.Models.Planning;

namespace AzurLaneModManager.Importing.Models.Reviewing;

/// <summary>
/// A file of a reviewed mod that the import does not install, with the importer's issue for it.
/// </summary>
public sealed class LeftOutFile
{
    /// <summary>
    /// For one of the mod's unused files, its path with the mod (see <see cref="ProposedMod.UnusedFilePaths"/>); for a
    /// file left out of the mod (see <see cref="ProposedMod.LeftOutFilePaths"/>), its path on disk.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// The importer's issue for the file, or for a directory above it inside the mod's that the importer reported
    /// whole; null when there is none: the file is no game file, or the mod is reviewed again without the importer's
    /// issues.
    /// </summary>
    public ImportIssue? Issue { get; }

    public LeftOutFile(string path, ImportIssue? issue)
    {
        Path = path;
        Issue = issue;
    }
}
