namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// One line of a reviewed mod's files: a file by its game path, or a file of an exported mod that changed or is missing
/// since the export, which is shown as a warning.
/// </summary>
public sealed class ReviewedFileLine
{
    public string Text { get; }

    /// <summary>
    /// Whether the line is in the warning's colour: the file changed since the export, is missing, or is not a game file.
    /// </summary>
    public bool IsWarning { get; }

    public ReviewedFileLine(string text, bool isWarning)
    {
        Text = text;
        IsWarning = isWarning;
    }
}
