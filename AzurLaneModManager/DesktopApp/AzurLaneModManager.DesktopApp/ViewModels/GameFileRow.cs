using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// One row of the game files on a mod's details page: the file's name, its game directory and size, whether it is new
/// or replaced, and where on this PC its new content comes from.
/// </summary>
public sealed class GameFileRow
{
    public EditedModFile File { get; }

    /// <summary>
    /// The file's name in the game.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// "live2d · 1.4 MB": the game directory (or that it is not known yet) and the size, for a replaced file the size it
    /// had and the one it gets ("1.4 MB → 1.6 MB").
    /// </summary>
    public string Details { get; }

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

    /// <summary>
    /// The row of <paramref name="file"/>; <paramref name="sourceLength"/> is the size of its file on this PC, or null
    /// when it has none or the size could not be read.
    /// </summary>
    public GameFileRow(EditedModFile file, long? sourceLength)
    {
        File = file;

        Name = file.FileName;
        Details = DisplayableText.ModEditing.FileDetails(file.GameDirectory ?? DisplayableText.ModEditing.GameDirectoryUnknown, DescribeSize(file, sourceLength));
        Badge = file.IsAdded ? DisplayableText.ModEditing.FileAdded : file.IsReplaced ? DisplayableText.ModEditing.FileReplaced : null;
        Source = file.SourcePath is null ? null : DisplayableText.ModEditing.From(file.SourcePath);
    }

    private static string DescribeSize(EditedModFile file, long? sourceLength)
    {
        string? originalSize = file.Original is null ? null : DisplayableText.ModEditing.Size(file.Original.ContentLength);
        if (file.SourcePath is null)
            return originalSize ?? DisplayableText.ModEditing.SizeUnknown;

        string newSize = sourceLength is long length ? DisplayableText.ModEditing.Size(length) : DisplayableText.ModEditing.SizeUnknown;
        return originalSize is null ? newSize : DisplayableText.ModEditing.SizeChange(originalSize, newSize);
    }
}
