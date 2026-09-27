using AzurLaneModManager.Core.Events;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Events;

/// <summary>
/// The search for the Api changed state: it started, found the Api, or gave up.
/// </summary>
public sealed class ApiDiscoveryStateChanged : AppEvent
{
    public ApiDiscoveryState State { get; }

    /// <summary>
    /// The Api that was found, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/>.
    /// </summary>
    public DiscoveredApi? Api { get; }

    public ApiDiscoveryStateChanged(ApiDiscoveryState state, DiscoveredApi? api)
    {
        State = state;
        Api = api;
    }
}
