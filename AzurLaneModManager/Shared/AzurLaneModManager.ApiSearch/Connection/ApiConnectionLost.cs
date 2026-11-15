using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Connection;

/// <summary>
/// A request to the found Api could not connect, so the Api is lost (<see cref="ApiDiscoveryState.NotFound"/>) and the app searches for it again.
/// Published once per loss, however many requests failed.
/// </summary>
public sealed class ApiConnectionLost : AppEvent
{
    /// <summary>
    /// The Api that could no longer be reached.
    /// </summary>
    public DiscoveredApi Api { get; }

    public ApiConnectionLost(DiscoveredApi api)
    {
        Api = api;
    }
}
