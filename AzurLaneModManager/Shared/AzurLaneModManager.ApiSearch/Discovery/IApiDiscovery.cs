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
    /// The Api to use, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/>; null in every other state.
    /// </summary>
    DiscoveredApi? Api { get; }

    /// <summary>
    /// The Api that answered, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/> or <see cref="ApiDiscoveryState.OtherVersion"/>; null in every other state.
    /// One of another build is only for the routes that stay the same in every version (the update check), never to use.
    /// </summary>
    DiscoveredApi? AnsweringApi { get; }

    /// <summary>
    /// Ask the found Api whether it is still there (<see cref="ApiConnectionCheck"/>), for a page that shows the connection or before a change the user waits for; when it is
    ///  not, the app searches again.
    /// Nothing is asked while no Api is found.
    /// </summary>
    Task CheckConnectionAsync();
}
