namespace AzurLaneModManager.ApiSearch;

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
}
