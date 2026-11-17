using AzurLaneModManager.ApiSearch.Discovery;


namespace AzurLaneModManager.FetchableResources.Tests.Support;

/// <summary>
/// Plays the app's search for the mod server: the test says whether it found one.
/// </summary>
internal sealed class FakeApiDiscovery : IApiDiscovery
{
    public ApiDiscoveryState State { get; set; } = ApiDiscoveryState.NotStarted;

    public DiscoveredApi? Api { get; set; }

    public DiscoveredApi? AnsweringApi => Api;

    public Task CheckConnectionAsync() =>
        Task.CompletedTask;
}
