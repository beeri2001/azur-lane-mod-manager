namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// What <see cref="ModMetadataFileReader"/> read from a mod's directory: the metadata file, unless it could not be read, and what is wrong with it or with the directory.
/// </summary>
public sealed class ModMetadataFileReading
{
    /// <summary>
    /// The metadata file as it is written, or null when it cannot be read (<see cref="ModMetadataFileProblem.Unreadable"/>,
    ///  <see cref="ModMetadataFileProblem.VersionUnknown"/>).
    /// </summary>
    public ModMetadataFile? File { get; }

    public IReadOnlyList<ModMetadataFileIssue> Issues { get; }

    public ModMetadataFileReading(ModMetadataFile? file, IReadOnlyList<ModMetadataFileIssue> issues)
    {
        File = file;
        Issues = issues;
    }
}
