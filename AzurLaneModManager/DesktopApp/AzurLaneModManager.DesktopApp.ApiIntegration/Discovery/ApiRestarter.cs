using AzurLaneModManager.ApiContract.Requests.Server;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

/// <summary>
/// Restarts the found mod server, on this PC or on another machine, and finds it again afterwards (<see cref="RestartServerRequest"/>).
/// The mod server accepts the restart at once and stops on its own; after a second the restart waits for it to answer again at the same address, and then searches for
///  it, since the restarted one read its settings again and may listen on another port.
/// While it restarts, <see cref="ApiRestartChanged"/> says so.
/// </summary>
public sealed class ApiRestarter
{
    // The old mod server still answers for a moment after it accepted the restart.
    private static readonly TimeSpan StopWait = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    // A restarted mod server answers again within seconds, unless it moved to another port.
    private static readonly TimeSpan DefaultReturnTimeout = TimeSpan.FromSeconds(15);

    private readonly DesktopApiDiscovery _discovery;
    private readonly ApiRequestSender _requestSender;
    private readonly ApiIdentityChecker _identityChecker;
    private readonly ApiSearchSettings _searchSettings;
    private readonly IEventBus _eventBus;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _returnTimeout;

    /// <param name="discovery">The app's search, which found the mod server and finds it again.</param>
    /// <param name="requestSender">Sends the restart.</param>
    /// <param name="identityChecker">Asks whether the mod server answers again.</param>
    /// <param name="searchSettings">How long the mod server gets to answer.</param>
    /// <param name="eventBus">Where <see cref="ApiRestartChanged"/> is published.</param>
    /// <param name="timeProvider">The clock the restart waits by.</param>
    /// <param name="returnTimeout">How long the restarted mod server gets to answer at the same address; 15 seconds when not given.</param>
    public ApiRestarter(
        DesktopApiDiscovery discovery,
        ApiRequestSender requestSender,
        ApiIdentityChecker identityChecker,
        ApiSearchSettings searchSettings,
        IEventBus eventBus,
        TimeProvider timeProvider,
        TimeSpan? returnTimeout = null)
    {
        _discovery = discovery;
        _requestSender = requestSender;
        _identityChecker = identityChecker;
        _searchSettings = searchSettings;
        _eventBus = eventBus;
        _timeProvider = timeProvider;
        _returnTimeout = returnTimeout ?? DefaultReturnTimeout;
    }

    /// <summary>
    /// Restart the found mod server, and search for it again once it restarted; does nothing while no mod server is found.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the restart.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise; the search for it starts again.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time.</exception>
    /// <exception cref="Exception">A step of the search failed unexpectedly; see <see cref="DesktopApiDiscovery.SearchAsync"/>.</exception>
    public async Task RestartAsync()
    {
        if (_discovery.Api is not DiscoveredApi api)
            return;

        _eventBus.Publish(new ApiRestartChanged(api.BaseUri));
        try
        {
            // The mod server accepts at once; the sender's own timeout is meant for uploads.
            using CancellationTokenSource answerTimeout = new CancellationTokenSource(_searchSettings.VerifyTimeout);
            HttpResponseMessage accepted = await _requestSender.SendAsync(api, new RestartServerRequest(), answerTimeout.Token);
            accepted.Dispose();

            await Task.Delay(StopWait, _timeProvider);
            await WaitForAnswerAsync(api.BaseUri);
            await _discovery.SearchAsync();
        }
        finally
        {
            _eventBus.Publish(new ApiRestartChanged(null));
        }
    }

    // Asks the mod server at baseUri again and again until it answers, for at most the return timeout.
    private async Task WaitForAnswerAsync(Uri baseUri)
    {
        long startedAt = _timeProvider.GetTimestamp();
        while (_timeProvider.GetElapsedTime(startedAt) < _returnTimeout && !await _identityChecker.IsApiAsync(baseUri, _searchSettings.VerifyTimeout))
            await Task.Delay(PollInterval, _timeProvider);
    }
}
