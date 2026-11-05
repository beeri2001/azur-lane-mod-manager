using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Scanning;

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
    /// The game directory in lower case, from the game path its bundle names. Null only while the planner works, for a
    /// file that is not a usable bundle, which it leaves out of its mod; every file of a planned mod has one.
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

    /// <summary>
    /// Whether the file goes to another game path than its name or the game directory it is in says: its bundle names
    /// another one (the file was renamed, or put in another game directory).
    /// </summary>
    public bool IsNamedOtherwise { get; }

    /// <summary>
    /// Whether the file is a stray one of another skin than the rest of its mod, which keeps the mod from being uploaded
    /// (<see cref="Reviewing.ModReviewProblem.FilesOfOtherSkin"/>); so a failed upload, which keeps its files, has none.
    /// </summary>
    public bool IsOfOtherSkin { get; private set; }

    public ProposedFile(string sourcePath, string fileName, string? gameDirectory, bool isChangedSinceExport = false, bool isNamedOtherwise = false)
    {
        SourcePath = sourcePath;
        FileName = fileName;
        GameDirectory = gameDirectory;
        IsChangedSinceExport = isChangedSinceExport;
        IsNamedOtherwise = isNamedOtherwise;

        Id = Guid.NewGuid();
        TargetPath = gameDirectory is null ? null : $"{AzurLaneFileConstants.AssetBundlesDirectory}/{gameDirectory}/{fileName}";
    }

    internal void MarkAsOfOtherSkin() =>
        IsOfOtherSkin = true;

    internal static class Factory
    {
        /// <summary>
        /// The mod's file for the scanned <paramref name="file"/>, found in a directory that names
        /// <paramref name="directoryGameDirectory"/>, in lower case (a game directory, or the name of a directory that
        /// stands for one, such as a misspelled one; null when it names none): where its bundle says it goes, when it is a
        /// usable bundle; otherwise in no game directory, for the planner to leave out (<see cref="InvalidGameFileFilter"/>).
        /// </summary>
        internal static ProposedFile FromScannedFile(ScannedFile file, string? directoryGameDirectory, bool isChangedSinceExport = false)
        {
            if (!file.IsUsableBundle)
                return new ProposedFile(file.Path, file.Name, null, isChangedSinceExport);

            string fileName = file.GameFileName!;
            string gameDirectory = file.GameDirectory!;

            // Its name says another file, or the game directory it was found in says another one.
            bool isNamedOtherwise = !string.Equals(fileName, file.Name, StringComparison.OrdinalIgnoreCase)
                || (directoryGameDirectory is not null && directoryGameDirectory != gameDirectory);

            return new ProposedFile(file.Path, fileName, gameDirectory, isChangedSinceExport, isNamedOtherwise);
        }
    }
}
