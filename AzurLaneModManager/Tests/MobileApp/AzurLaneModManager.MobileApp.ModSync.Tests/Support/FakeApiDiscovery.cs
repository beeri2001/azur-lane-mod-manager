using AzurLaneModManager.ApiSearch.Discovery;



namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// Plays the phone's search for the Api: the test says whether it found one.
/// </summary>
internal sealed class FakeApiDiscovery : IApiDiscovery
{
    public ApiDiscoveryState State { get; set; } = ApiDiscoveryState.NotStarted;

    public DiscoveredApi? Api { get; set; }

    public DiscoveredApi? AnsweringApi => Api;

    public Task CheckConnectionAsync() =>
        Task.CompletedTask;
}
