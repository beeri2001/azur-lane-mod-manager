using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// A network on which the given addresses are advertised, at once.
/// </summary>
public sealed class FakeNetworkBrowser : IApiNetworkBrowser
{
    private readonly IReadOnlyList<Uri> _advertisedUris;

    public int BrowseCount { get; private set; }

    public FakeNetworkBrowser(params Uri[] advertisedUris)
    {
        _advertisedUris = advertisedUris;
    }

    public Task<IReadOnlyList<Uri>> BrowseAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        BrowseCount++;

        return Task.FromResult(_advertisedUris);
    }
}
