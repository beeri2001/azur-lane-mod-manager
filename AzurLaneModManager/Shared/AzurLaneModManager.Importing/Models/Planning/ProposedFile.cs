using AzurLaneModManager.AzurLaneFiles;

namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// One bundle of a proposed mod: where it is on disk, and where it goes in the game.
/// </summary>
public sealed class ProposedFile
{
    /// <summary>
    /// Identifies the file where it is kept (the desktop app keeps the proposals of failed uploads).
    /// </summary>
    public Guid Id { get; }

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

    /// <summary>
    /// Whether the file has another size or hash than the metadata file of its mod says (a mod in the suite's own
    /// format, <see cref="ManualReviewReason.ListedFileChanged"/>); it is uploaded as it is now.
    /// </summary>
    public bool IsChangedSinceExport { get; }

    public ProposedFile(string sourcePath, string fileName, string? gameDirectory, bool isChangedSinceExport = false)
    {
        SourcePath = sourcePath;
        FileName = fileName;
        GameDirectory = gameDirectory;
        IsChangedSinceExport = isChangedSinceExport;

        Id = Guid.NewGuid();
        TargetPath = gameDirectory is null ? null : $"{AzurLaneFileConstants.AssetBundlesDirectory}/{gameDirectory}/{fileName}";
    }
}
