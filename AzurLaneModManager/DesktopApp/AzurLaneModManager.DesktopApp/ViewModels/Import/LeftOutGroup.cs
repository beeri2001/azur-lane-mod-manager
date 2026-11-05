namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// The files and directories the importer left out for one kind of reason ("Not recognized"), as the review lists them.
/// </summary>
public sealed class LeftOutGroup
{
    /// <summary>
    /// "Not recognized · 2".
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// What the kind means for the user.
    /// </summary>
    public string Hint { get; }

    /// <summary>
    /// The dot beside the title: how much the kind needs the user's look.
    /// </summary>
    public Color Color { get; }

    public IReadOnlyList<LeftOutItem> Items { get; }

    public LeftOutGroup(string title, string hint, Color color, IReadOnlyList<LeftOutItem> items)
    {
        Title = title;
        Hint = hint;
        Color = color;
        Items = items;
    }
}
