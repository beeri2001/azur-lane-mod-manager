using AzurLaneModManager.ApiSearch.Connection;

namespace AzurLaneModManager.ApiSearch.Discovery;

/// <summary>
/// An app's search for the Api: where it stands, and the Api it found.
/// Every change is published as an <see cref="ApiDiscoveryStateChanged"/>.
/// </summary>
public interface IApiDiscovery
{
    ApiDiscoveryState State { get; }

    /// <summary>
    /// The Api that was found, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/>; null in every other state.
    /// </summary>
    DiscoveredApi? Api { get; }

    /// <summary>
    /// Ask the found Api whether it is still there (<see cref="ApiConnectionCheck"/>), for a page that shows the connection; when it is not, the app searches again.
    /// Nothing is asked while no Api is found.
    /// </summary>
    Task CheckConnectionAsync();
}
