using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The mod server is looked for (and started) as soon as the app runs, while the window shows that it searches.
/// It is looked for again whenever a request can no longer reach it (<see cref="ApiConnectionLost"/>), for example after it was restarted on another port.
/// A mod server of another build is asked again and again until it is of the app's own build (<see cref="OtherBuildApiRecheck"/>), for example after it was updated.
/// </summary>
public sealed class FindModServer : IStartupJob
{
    private readonly DesktopApiDiscovery _apiDiscovery;
    private readonly OtherBuildApiRecheck _otherBuildRecheck;

    public string Description => "Searching for the mod server";

    public FindModServer(DesktopApiDiscovery apiDiscovery, OtherBuildApiRecheck otherBuildRecheck, IEventBus eventBus)
    {
        _apiDiscovery = apiDiscovery;
        _otherBuildRecheck = otherBuildRecheck;

        eventBus.Subscribe<ApiConnectionLost>(_ => _apiDiscovery.SearchAsync());
        eventBus.Subscribe<ApiDiscoveryStateChanged>(RecheckOtherBuildAsync);
    }

    public Task RunAsync() =>
        _apiDiscovery.SearchAsync();

    // The event bus reports a failure of the recheck.
    private Task RecheckOtherBuildAsync(ApiDiscoveryStateChanged discoveryChange)
    {
        if (discoveryChange.State != ApiDiscoveryState.OtherVersion || discoveryChange.AnsweringApi is not DiscoveredApi otherBuildApi)
            return Task.CompletedTask;

        return _otherBuildRecheck.RecheckAsync(otherBuildApi);
    }
}
