using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// One row of the game files on a mod's details page: the file's game path and size, whether it is new or replaced,
/// where on this PC its new content comes from, and what is wrong with it or odd about it.
/// </summary>
public sealed class GameFileRow
{
    private static readonly IReadOnlyDictionary<EditedModFileProblem, string> ProblemTexts = new Dictionary<EditedModFileProblem, string>
    {
        [EditedModFileProblem.NotBundle] = DisplayableText.ModEditing.FileNotBundle,
        [EditedModFileProblem.Damaged] = DisplayableText.ModEditing.FileDamaged,
        [EditedModFileProblem.Unreadable] = DisplayableText.ModEditing.FileUnreadable,
        [EditedModFileProblem.OtherKind] = DisplayableText.ModEditing.FileOtherKind,
        [EditedModFileProblem.UnsupportedKind] = DisplayableText.ModEditing.FileUnsupportedKind
    };

    public EditedModFile File { get; }

    /// <summary>
    /// The file's path in the game, "painting/duyisibao_tex"; for an unusable file its name on this PC.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// "1.4 MB": the size, for a replaced file the size it had and the one it gets ("1.4 MB → 1.6 MB").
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
    /// "Named 'Downloads\renamed_icon' on this PC, but the bundle is shipyardicon/duyisibao", for a file whose name or
    /// directory says another game path than its bundle; null otherwise.
    /// </summary>
    public string? NameNote { get; }

    public bool HasNameNote => NameNote is not null;

    /// <summary>
    /// Why the file cannot be one of the mod's game files; null for a usable one.
    /// </summary>
    public string? Problem { get; }

    public bool HasProblem => Problem is not null;

    /// <summary>
    /// The row of <paramref name="file"/>; <paramref name="sourceLength"/> is the size of its file on this PC, or null
    /// when it has none or the size could not be read.
    /// </summary>
    public GameFileRow(EditedModFile file, long? sourceLength)
    {
        File = file;

        Name = file.GameDirectory is null ? file.FileName : $"{file.GameDirectory}/{file.FileName}";
        Details = DescribeSize(file, sourceLength);
        Badge = file.Problem is not null ? null : file.IsAdded ? DisplayableText.ModEditing.FileAdded : file.IsReplaced ? DisplayableText.ModEditing.FileReplaced : null;
        Source = file.SourcePath is null ? null : DisplayableText.ModEditing.From(file.SourcePath);
        NameNote = file.IsNamedOtherwise && file.SourcePath is not null ? DescribeNameDifference(file.SourcePath, Name) : null;
        Problem = file.Problem is EditedModFileProblem problem ? ProblemTexts[problem] : null;
    }

    private static string DescribeNameDifference(string sourcePath, string gamePath)
    {
        string sourceDirectoryName = Path.GetFileName(Path.GetDirectoryName(sourcePath)) ?? string.Empty;
        return DisplayableText.ModEditing.NamedOtherwise(Path.Combine(sourceDirectoryName, Path.GetFileName(sourcePath)), gamePath);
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
