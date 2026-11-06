namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// What <see cref="ModLibraryStorage.ApplyEdit"/> changed in a mod's directory: the files it moved (the mod's replaced and removed ones into a backup, the new ones
///  into the mod) and the directory's new name.
/// It is handed back to <see cref="ModLibraryStorage.RevertEdit"/> when the catalog cannot be changed to match, or to <see cref="ModLibraryStorage.FinishEdit"/>
///  once it has been.
/// </summary>
public sealed class AppliedModEdit
{
    /// <summary>
    /// The mod's directory before the edit; the paths in <see cref="FileMoves"/> are inside it.
    /// </summary>
    internal string ModDirectory { get; }

    /// <summary>
    /// The mod's directory after the edit; the same as <see cref="ModDirectory"/> when the name did not change.
    /// </summary>
    internal string RenamedDirectory { get; }

    /// <summary>
    /// The files that were moved, in the order they were moved.
    /// </summary>
    internal IReadOnlyList<(string Source, string Destination)> FileMoves { get; }

    internal AppliedModEdit(string modDirectory, string renamedDirectory, IReadOnlyList<(string Source, string Destination)> fileMoves)
    {
        ModDirectory = modDirectory;
        RenamedDirectory = renamedDirectory;
        FileMoves = fileMoves;
    }
}
