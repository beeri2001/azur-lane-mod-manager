using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// One row of the game files on a mod's details page: the file's game path (or its name, while its game directory is not
/// known), whether it is new or replaced, and where on this PC its new content comes from.
/// </summary>
public sealed class GameFileRow
{
    public EditedModFile File { get; }

    public string Path { get; }

    /// <summary>
    /// "New" or "Replaced"; null for a file kept as it is.
    /// </summary>
    public string? Badge { get; }

    public bool HasBadge => Badge is not null;

    /// <summary>
    /// "From D:\Mods\...", for a new or replaced file; null for a file kept as it is.
    /// </summary>
    public string? Source { get; }

    public bool HasSource => Source is not null;

    public GameFileRow(EditedModFile file)
    {
        File = file;

        Path = file.TargetPath ?? $"{file.FileName} · {DisplayableText.ModEditing.GameDirectoryUnknown}";
        Badge = file.IsAdded ? DisplayableText.ModEditing.FileAdded : file.IsReplaced ? DisplayableText.ModEditing.FileReplaced : null;
        Source = file.SourcePath is null ? null : DisplayableText.ModEditing.From(file.SourcePath);
    }
}
