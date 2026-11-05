using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// One game file of a mod as its details page edits it: one of the mod's files, kept as it is or replaced by a file on
/// this PC (<see cref="SourcePath"/>), or a file the mod gains from this PC, which may be unusable
/// (<see cref="Problem"/>).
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
    /// The game directory in lower case; null for an unusable file.
    /// </summary>
    public string? GameDirectory { get; }

    /// <summary>
    /// The file on this PC that is sent as the file's new content; null for a file kept as it is.
    /// </summary>
    public string? SourcePath { get; private set; }

    /// <summary>
    /// Whether the file on this PC has another name, or is in another game directory, than the game path its bundle names
    /// inside it, which is the one it gets.
    /// </summary>
    public bool IsNamedOtherwise { get; private set; }

    /// <summary>
    /// Why an added file cannot be one of the mod's game files; null for a usable one. Such a file keeps its name on this
    /// PC and has no game directory.
    /// </summary>
    public EditedModFileProblem? Problem { get; }

    /// <summary>
    /// The path in the game: the original's, or AssetBundles, then the <see cref="GameDirectory"/>, then the
    /// <see cref="FileName"/>. Null for an unusable file.
    /// </summary>
    public string? TargetPath =>
        Original?.TargetPath ?? (GameDirectory is null ? null : $"{AzurLaneFileConstants.AssetBundlesDirectory}/{GameDirectory}/{FileName}");

    public bool IsAdded => Original is null;

    public bool IsReplaced => Original is not null && SourcePath is not null;

    private EditedModFile(ModFile? original, string fileName, string? gameDirectory, string? sourcePath, bool isNamedOtherwise, EditedModFileProblem? problem)
    {
        Original = original;
        FileName = fileName;
        GameDirectory = gameDirectory;
        SourcePath = sourcePath;
        IsNamedOtherwise = isNamedOtherwise;
        Problem = problem;
    }

    /// <summary>
    /// Send <paramref name="sourcePath"/> as the file's content (see <see cref="IsNamedOtherwise"/>).
    /// </summary>
    internal void Replace(string sourcePath, bool isNamedOtherwise)
    {
        SourcePath = sourcePath;
        IsNamedOtherwise = isNamedOtherwise;
    }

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

            return new EditedModFile(file, pathParts[^1], gameDirectory, null, false, null);
        }

        /// <summary>
        /// A file the mod gains from <paramref name="sourcePath"/>, named <paramref name="fileName"/> in the game, in
        /// <paramref name="gameDirectory"/>; see <see cref="IsNamedOtherwise"/>.
        /// </summary>
        public static EditedModFile ForSource(string sourcePath, string fileName, string gameDirectory, bool isNamedOtherwise) =>
            new EditedModFile(null, fileName, gameDirectory, sourcePath, isNamedOtherwise, null);

        /// <summary>
        /// A file added from <paramref name="sourcePath"/> that cannot be one of the mod's game files.
        /// </summary>
        public static EditedModFile ForUnusableSource(string sourcePath, EditedModFileProblem problem) =>
            new EditedModFile(null, Path.GetFileName(sourcePath), null, sourcePath, false, problem);
    }
}
