using System.Text.Json;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.FetchableResources;

/// <summary>
/// Brings the game's ships and characters up to date before something that depends on them, such as an import: has the mod server fetch the resources it did not
///  fetch a moment ago, then has the app read again what changed.
/// It is a best effort: when the mod server cannot fetch them, or not in time, the app goes on with what the mod server holds.
/// </summary>
public sealed class OutdatedResourceRefresher
{
    /// <summary>
    /// How long the app waits for the mod server's fetch: enough for a slow one, such as a Raspberry Pi, to take in a new ship list.
    /// The mod server finishes a fetch that takes longer, for the next time.
    /// </summary>
    public static readonly TimeSpan MaximumWait = TimeSpan.FromSeconds(15);

    /// <summary>
    /// How long the mod server may take before the wait shows as progress, so a mod server with nothing to fetch does not make the progress window flash.
    /// </summary>
    public static readonly TimeSpan ProgressDelay = TimeSpan.FromMilliseconds(500);

    private readonly IApiDiscovery _apiDiscovery;
    private readonly FetchableResourceClient _client;
    private readonly FetchableResourceVersionService _versionService;
    private readonly IProgressService _progressService;
    private readonly TimeProvider _timeProvider;

    public OutdatedResourceRefresher(IApiDiscovery apiDiscovery, FetchableResourceClient client, FetchableResourceVersionService versionService, IProgressService progressService, TimeProvider timeProvider)
    {
        _apiDiscovery = apiDiscovery;
        _client = client;
        _versionService = versionService;
        _progressService = progressService;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Have the mod server that was found fetch its outdated resources, and complete once the app has read again those that changed.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        if (_apiDiscovery.Api is DiscoveredApi api)
            await TryFetchOutdatedAsync(api, cancellationToken);

        await _versionService.CheckAsync();
    }

    private async Task TryFetchOutdatedAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeLimit = new CancellationTokenSource(MaximumWait, _timeProvider);
        using CancellationTokenSource waitCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeLimit.Token);
        try
        {
            await ShowProgressWhileBusyAsync(_client.RefreshOutdatedAsync(api, waitCancellation.Token));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // It took too long: the app goes on with what the mod server holds.
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or ModServerRefusedException)
        {
            // The same: the maintenance page tells how the mod server's last fetch ended.
        }
    }

    private async Task ShowProgressWhileBusyAsync(Task fetch)
    {
        await Task.WhenAny(fetch, Task.Delay(ProgressDelay, _timeProvider));

        using ProgressOperation? operation = fetch.IsCompleted ? null : _progressService.StartOperation(FetchableResourceProgressKind.Refresh);
        await fetch;
    }
}
