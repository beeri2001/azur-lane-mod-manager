using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The mod server is looked for (and started) as soon as the app runs, while the window shows that it searches.
/// It is looked for again whenever a request can no longer reach it (<see cref="ApiConnectionLost"/>), for example after it was restarted on another port.
/// </summary>
public sealed class FindModServer : IStartupJob
{
    private readonly DesktopApiDiscovery _apiDiscovery;

    public string Description => "Searching for the mod server";

    public FindModServer(DesktopApiDiscovery apiDiscovery, IEventBus eventBus)
    {
        _apiDiscovery = apiDiscovery;

        eventBus.Subscribe<ApiConnectionLost>(_ => _apiDiscovery.SearchAsync());
    }

    public Task RunAsync() =>
        _apiDiscovery.SearchAsync();
}
