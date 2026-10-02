namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// One bundle of a proposed mod: where it is on disk, and where it goes in the game.
/// </summary>
public sealed class ProposedFile
{
    public string SourcePath { get; }

    public string FileName { get; }

    /// <summary>
    /// The game folder in lower case, or null when it is not known yet.
    /// </summary>
    public string? GameFolder { get; }

    /// <summary>
    /// The path in the game: AssetBundles, then the <see cref="GameFolder"/>, then the <see cref="FileName"/>. Null
    /// when the game folder is not known yet.
    /// </summary>
    public string? TargetPath { get; }

    public ProposedFile(string sourcePath, string fileName, string? gameFolder)
    {
        SourcePath = sourcePath;
        FileName = fileName;
        GameFolder = gameFolder;
        TargetPath = gameFolder is null ? null : $"AssetBundles/{gameFolder}/{fileName}";
    }
}
