using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// One row of the unused files on a mod's details page: the file's path inside the mod's directory and its size, whether
/// it is new or replaced, and where on this PC its new content comes from.
/// </summary>
public sealed class UnusedFileRow
{
    public EditedUnusedFile File { get; }

    /// <summary>
    /// The file's path inside the mod's directory, "notes/readme.txt".
    /// </summary>
    public string Name => File.Path;

    /// <summary>
    /// "12 KB": the size, for a replaced file the size it had and the one it gets ("12 KB → 14 KB").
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
    public UnusedFileRow(EditedUnusedFile file, long? sourceLength)
    {
        File = file;

        Details = DescribeSize(file, sourceLength);
        Badge = file.IsAdded ? DisplayableText.ModEditing.FileAdded : file.IsReplaced ? DisplayableText.ModEditing.FileReplaced : null;
        Source = file.SourcePath is null ? null : DisplayableText.ModEditing.From(file.SourcePath);
    }

    private static string DescribeSize(EditedUnusedFile file, long? sourceLength)
    {
        string? originalSize = file.Original is null ? null : DisplayableText.ModEditing.Size(file.Original.ContentLength);
        if (file.SourcePath is null)
            return originalSize ?? DisplayableText.ModEditing.SizeUnknown;

        string newSize = sourceLength is long length ? DisplayableText.ModEditing.Size(length) : DisplayableText.ModEditing.SizeUnknown;
        return originalSize is null ? newSize : DisplayableText.ModEditing.SizeChange(originalSize, newSize);
    }
}
