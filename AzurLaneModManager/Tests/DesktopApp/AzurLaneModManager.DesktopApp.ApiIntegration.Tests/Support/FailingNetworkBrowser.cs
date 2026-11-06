using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// A network browse that fails with an error the search does not expect.
/// </summary>
public sealed class FailingNetworkBrowser : IApiNetworkBrowser
{
    public Task<IReadOnlyList<Uri>> BrowseAsync(TimeSpan duration, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The network browse failed.");
}
