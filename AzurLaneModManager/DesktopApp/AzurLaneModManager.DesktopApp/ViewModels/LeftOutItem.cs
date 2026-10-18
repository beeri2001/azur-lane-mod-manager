namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// One file or directory the importer put in no proposed mod, as the review lists it.
/// </summary>
public sealed class LeftOutItem
{
    /// <summary>
    /// Its path within what was imported.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Why it was left out: "A note".
    /// </summary>
    public string Reason { get; }

    public LeftOutItem(string path, string reason)
    {
        Path = path;
        Reason = reason;
    }
}
