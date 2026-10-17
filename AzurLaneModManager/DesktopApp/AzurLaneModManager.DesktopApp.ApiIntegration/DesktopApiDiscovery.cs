using System.Diagnostics;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiSearch;

namespace AzurLaneModManager.DesktopApp.ApiIntegration;

/// <summary>
/// Finds the Api for the desktop app: the address the user typed in last time, then this PC, then the Apis that
/// advertise themselves on the network. When none answers, it starts the Api that ships with the desktop app and waits
/// for it; an Api on another device is never started.
/// </summary>
public sealed class DesktopApiDiscovery : IApiDiscovery
{
    private static readonly TimeSpan StartedApiPollInterval = TimeSpan.FromMilliseconds(500);

    private readonly ApiSearchState _searchState;
    private readonly SavedApiAddress _savedAddress;
    private readonly ApiIdentityChecker _identityChecker;
    private readonly IApiNetworkBrowser _networkBrowser;
    private readonly IShippedApiLauncher _shippedApiLauncher;
    private readonly ApiSearchSettings _searchSettings;

    public ApiDiscoveryState State => _searchState.State;

    public DiscoveredApi? Api => _searchState.Api;

    /// <summary>
    /// The address the user typed in last time, when there is one.
    /// </summary>
    public string? SavedAddress => _savedAddress.Saved;

    /// <summary>
    /// <see cref="SavedAddress"/> as the Api's base address, when there is one.
    /// </summary>
    public Uri? SavedBaseUri => _savedAddress.SavedBaseUri;

    public DesktopApiDiscovery(
        ApiSearchState searchState,
        SavedApiAddress savedAddress,
        ApiIdentityChecker identityChecker,
        IApiNetworkBrowser networkBrowser,
        IShippedApiLauncher shippedApiLauncher,
        ApiSearchSettings searchSettings)
    {
        _searchState = searchState;
        _savedAddress = savedAddress;
        _identityChecker = identityChecker;
        _networkBrowser = networkBrowser;
        _shippedApiLauncher = shippedApiLauncher;
        _searchSettings = searchSettings;
    }

    /// <summary>
    /// Look for the Api, and start the shipped one when none answers; ends with <see cref="ApiDiscoveryState.Found"/>
    /// or <see cref="ApiDiscoveryState.NotFound"/>. A search that still runs is overtaken and stops reporting.
    /// </summary>
    /// <exception cref="Exception">A step failed unexpectedly; the search ended as not found first.</exception>
    public Task SearchAsync() =>
        Task.Run(RunSearchAsync);

    /// <summary>
    /// Use an address typed in by the user (for example "192.168.1.20" or "raspberrypi.local:5050"); a search that runs
    /// is overtaken. The address is remembered when it answers like the Api. Returns whether it did.
    /// </summary>
    public async Task<bool> UseAddressAsync(string address)
    {
        Uri? baseUri = await _savedAddress.TryUseAsync(address, _searchSettings.VerifyTimeout);
        if (baseUri is null)
            return false;

        _searchState.ReportFound(new DiscoveredApi(AppIdentity.Name, baseUri));
        return true;
    }

    private async Task RunSearchAsync()
    {
        int searchId = _searchState.BeginSearch();
        DiscoveredApi? api = null;

        try
        {
            api = await FindRunningApiAsync(searchId) ?? await StartShippedApiAsync(searchId);
        }
        finally
        {
            // Also when a step failed, so the search never stays on "searching".
            if (api is null)
                _searchState.TryReportNotFound(searchId);
            else
                _searchState.TryReportFound(searchId, api);
        }
    }

    private async Task<DiscoveredApi?> FindRunningApiAsync(int searchId)
    {
        if (await _savedAddress.FindSavedApiAsync(_searchSettings.VerifyTimeout) is Uri savedUri)
            return new DiscoveredApi(AppIdentity.Name, savedUri);

        if (_searchState.IsCurrent(searchId) && await AnswersLikeApiAsync(_searchSettings.LocalBaseUri))
            return new DiscoveredApi(AppIdentity.Name, _searchSettings.LocalBaseUri);

        if (!_searchState.IsCurrent(searchId))
            return null;

        // A computer can advertise several addresses (a virtual adapter's among them), so each is tried.
        IReadOnlyList<Uri> advertisedUris = await _networkBrowser.BrowseAsync(_searchSettings.NetworkSearchTime, CancellationToken.None);
        foreach (Uri advertisedUri in advertisedUris)
        {
            if (_searchState.IsCurrent(searchId) && await AnswersLikeApiAsync(advertisedUri))
                return new DiscoveredApi(AppIdentity.Name, advertisedUri);
        }

        return null;
    }

    // Not when the search was overtaken: the user chose another Api.
    private async Task<DiscoveredApi?> StartShippedApiAsync(int searchId)
    {
        if (!_searchState.IsCurrent(searchId) || !_shippedApiLauncher.TryStart() || !_searchState.TryReportStarting(searchId))
            return null;

        Stopwatch waited = Stopwatch.StartNew();
        while (waited.Elapsed < _searchSettings.StartTimeout && _searchState.IsCurrent(searchId))
        {
            if (await AnswersLikeApiAsync(_searchSettings.LocalBaseUri))
                return new DiscoveredApi(AppIdentity.Name, _searchSettings.LocalBaseUri);

            await Task.Delay(StartedApiPollInterval);
        }

        return null;
    }

    private Task<bool> AnswersLikeApiAsync(Uri baseUri) =>
        _identityChecker.IsApiAsync(baseUri, _searchSettings.VerifyTimeout);
}
