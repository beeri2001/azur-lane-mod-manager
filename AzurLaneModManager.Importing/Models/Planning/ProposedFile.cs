using AzurLaneModManager.Core.AzurLaneFiles;

namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// One bundle of a proposed mod: where it is on disk, and where it goes in the game.
/// </summary>
public sealed class ProposedFile
{
    public string SourcePath { get; }

    public string FileName { get; }

    /// <summary>
    /// The game directory in lower case, or null when it is not known yet.
    /// </summary>
    public string? GameDirectory { get; }

    /// <summary>
    /// The path in the game: AssetBundles, then the <see cref="GameDirectory"/>, then the <see cref="FileName"/>. Null
    /// when the game directory is not known yet.
    /// </summary>
    public string? TargetPath { get; }

    public ProposedFile(string sourcePath, string fileName, string? gameDirectory)
    {
        SourcePath = sourcePath;
        FileName = fileName;
        GameDirectory = gameDirectory;

        TargetPath = gameDirectory is null ? null : $"{AzurLaneFileConstants.AssetBundlesDirectory}/{gameDirectory}/{fileName}";
    }
}
