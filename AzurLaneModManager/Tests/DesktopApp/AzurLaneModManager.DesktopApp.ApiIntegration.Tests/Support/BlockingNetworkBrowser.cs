using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// A network browse that waits for the test: it says when it started, and finds nothing once the test lets it finish.
/// </summary>
public sealed class BlockingNetworkBrowser : IApiNetworkBrowser
{
    private readonly TaskCompletionSource _browsing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completes once the search is browsing.
    /// </summary>
    public Task Browsing => _browsing.Task;

    public async Task<IReadOnlyList<Uri>> BrowseAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        _browsing.TrySetResult();
        await _finish.Task;

        return [];
    }

    public void Finish() =>
        _finish.SetResult();
}
