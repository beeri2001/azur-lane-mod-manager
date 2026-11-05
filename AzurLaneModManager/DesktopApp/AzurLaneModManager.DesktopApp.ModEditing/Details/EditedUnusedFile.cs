using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// One unused file of a mod (see <see cref="ModUnusedFile"/>) as its details page edits it: one of the mod's, kept as it
/// is or replaced by a file on this PC (<see cref="SourcePath"/>), or one the mod gains from this PC.
/// </summary>
public sealed class EditedUnusedFile
{
    /// <summary>
    /// The mod's unused file this one is, or null for one the mod gains.
    /// </summary>
    public ModUnusedFile? Original { get; }

    /// <summary>
    /// Its path inside the mod's directory (see <see cref="ModUnusedFile.Path"/>): the original's, or the name of the file
    /// on this PC for one the mod gains.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// The file on this PC that is sent as its new content; null for one kept as it is.
    /// </summary>
    public string? SourcePath { get; private set; }

    public bool IsAdded => Original is null;

    public bool IsReplaced => Original is not null && SourcePath is not null;

    private EditedUnusedFile(ModUnusedFile? original, string path, string? sourcePath)
    {
        Original = original;
        Path = path;
        SourcePath = sourcePath;
    }

    /// <summary>
    /// Send <paramref name="sourcePath"/> as the file's content.
    /// </summary>
    internal void Replace(string sourcePath) =>
        SourcePath = sourcePath;

    /// <summary>
    /// Creates edited unused files.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// One of the mod's unused files, kept as it is.
        /// </summary>
        public static EditedUnusedFile ForModFile(ModUnusedFile file) =>
            new EditedUnusedFile(file, file.Path, null);

        /// <summary>
        /// An unused file the mod gains from <paramref name="sourcePath"/>, at the top of its unused files, under the
        /// file's name.
        /// </summary>
        public static EditedUnusedFile ForSource(string sourcePath) =>
            new EditedUnusedFile(null, System.IO.Path.GetFileName(sourcePath), sourcePath);
    }
}
