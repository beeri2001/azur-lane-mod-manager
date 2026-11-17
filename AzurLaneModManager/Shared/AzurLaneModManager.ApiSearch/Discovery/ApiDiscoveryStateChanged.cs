using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Discovery;

/// <summary>
/// The search for the Api changed state: it started, found the Api, or gave up.
/// </summary>
public sealed class ApiDiscoveryStateChanged : AppEvent
{
    public ApiDiscoveryState State { get; }

    /// <summary>
    /// The Api that answered, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/> or <see cref="ApiDiscoveryState.OtherVersion"/>; null in every other state.
    /// One of another build is only for the routes that stay the same in every version (the update check), never to use.
    /// </summary>
    public DiscoveredApi? AnsweringApi { get; }

    /// <summary>
    /// The Api to use, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/>; null in every other state.
    /// </summary>
    public DiscoveredApi? Api =>
        State == ApiDiscoveryState.Found ? AnsweringApi : null;

    public ApiDiscoveryStateChanged(ApiDiscoveryState state, DiscoveredApi? answeringApi)
    {
        State = state;
        AnsweringApi = answeringApi;
    }
}
