using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;


namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The mod server is looked for (and started) as soon as the app runs, while the window shows that it searches.
/// </summary>
public sealed class ModServerSearch : IStartupWork
{
    private readonly DesktopApiDiscovery _apiDiscovery;

    public string Description => "Searching for the mod server";

    public ModServerSearch(DesktopApiDiscovery apiDiscovery)
    {
        _apiDiscovery = apiDiscovery;
    }

    public Task RunAsync() =>
        _apiDiscovery.SearchAsync();
}
