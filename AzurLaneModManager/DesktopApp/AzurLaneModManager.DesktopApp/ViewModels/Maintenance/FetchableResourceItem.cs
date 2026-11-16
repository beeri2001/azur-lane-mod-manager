namespace AzurLaneModManager.DesktopApp.ViewModels.Maintenance;

/// <summary>
/// One of the mod server's fetchable resources on the maintenance page: its name, the version the mod server holds, and how its last fetch ended.
/// </summary>
public sealed class FetchableResourceItem
{
    public string Name { get; }

    public string VersionText { get; }

    public string LastFetchText { get; }

    /// <summary>
    /// Whether the last fetch did not take the list in, so the mod server kept what it held.
    /// </summary>
    public bool IsLastFetchFailed { get; }

    public FetchableResourceItem(string name, string versionText, string lastFetchText, bool isLastFetchFailed)
    {
        Name = name;
        VersionText = versionText;
        LastFetchText = lastFetchText;
        IsLastFetchFailed = isLastFetchFailed;
    }
}
