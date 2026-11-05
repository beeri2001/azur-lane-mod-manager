namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// One file or directory the importer did not install, as the review lists it: put in no proposed mod, or kept with one
/// as an unused file.
/// </summary>
public sealed class LeftOutItem
{
    /// <summary>
    /// Its path within what was imported, or within its mod's directory.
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
