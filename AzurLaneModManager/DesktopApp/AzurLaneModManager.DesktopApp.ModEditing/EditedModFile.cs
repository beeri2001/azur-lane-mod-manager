using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// One game file of a mod as its details page edits it: one of the mod's files, kept as it is or replaced by a file on
/// this PC (<see cref="SourcePath"/>), or a file the mod gains from this PC. A gained file may not have its game directory
/// yet (<see cref="TargetPath"/> is then null), until the user picks one.
/// </summary>
public sealed class EditedModFile
{
    /// <summary>
    /// The mod's file this one is, or null for a file the mod gains.
    /// </summary>
    public ModFile? Original { get; }

    /// <summary>
    /// The name of the file in the game: the last part of its game path.
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// The game directory in lower case, or null when it is not known yet.
    /// </summary>
    public string? GameDirectory { get; private set; }

    /// <summary>
    /// The file on this PC that is sent as the file's new content; null for a file kept as it is.
    /// </summary>
    public string? SourcePath { get; private set; }

    /// <summary>
    /// The path in the game: the original's, or AssetBundles, then the <see cref="GameDirectory"/>, then the
    /// <see cref="FileName"/>. Null when the game directory is not known yet.
    /// </summary>
    public string? TargetPath =>
        Original?.TargetPath ?? (GameDirectory is null ? null : $"{AzurLaneFileConstants.AssetBundlesDirectory}/{GameDirectory}/{FileName}");

    public bool IsAdded => Original is null;

    public bool IsReplaced => Original is not null && SourcePath is not null;

    private EditedModFile(ModFile? original, string fileName, string? gameDirectory, string? sourcePath)
    {
        Original = original;
        FileName = fileName;
        GameDirectory = gameDirectory;
        SourcePath = sourcePath;
    }

    /// <summary>
    /// Send <paramref name="sourcePath"/> as the file's content.
    /// </summary>
    internal void Replace(string sourcePath) =>
        SourcePath = sourcePath;

    /// <summary>
    /// Put a gained file in <paramref name="gameDirectory"/>.
    /// </summary>
    internal void PlaceIn(string gameDirectory) =>
        GameDirectory = gameDirectory;

    /// <summary>
    /// Creates edited files.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// One of the mod's files, kept as it is.
        /// </summary>
        public static EditedModFile ForModFile(ModFile file)
        {
            string[] pathParts = file.TargetPath.Split('/');
            string? gameDirectory = pathParts.Length >= 3 ? pathParts[^2] : null;

            return new EditedModFile(file, pathParts[^1], gameDirectory, null);
        }

        /// <summary>
        /// A file the mod gains from <paramref name="sourcePath"/>, in <paramref name="gameDirectory"/> (null when it is not
        /// known yet).
        /// </summary>
        public static EditedModFile ForSource(string sourcePath, string? gameDirectory) =>
            new EditedModFile(null, Path.GetFileName(sourcePath), gameDirectory, sourcePath);
    }
}
