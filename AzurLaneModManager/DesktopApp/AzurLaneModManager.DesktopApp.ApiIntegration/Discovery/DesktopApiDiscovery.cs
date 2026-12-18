using System.Diagnostics;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Addresses;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.DesktopApp.ApiIntegration.Launching;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

/// <summary>
/// Finds the Api for the desktop app: the address the user typed in last time, then this PC, then the Apis that advertise themselves on the network.
/// When no Api answers at all, it starts the Api that ships with the desktop app and waits for it; an Api on another device is never started.
/// An Api built from another commit is not used (<see cref="ApiDiscoveryState.OtherVersion"/>), and the shipped one is not started in its place.
/// </summary>
public sealed class DesktopApiDiscovery : IApiDiscovery
{
    private static readonly TimeSpan StartedApiPollInterval = TimeSpan.FromMilliseconds(500);

    private readonly ApiSearchState _searchState;
    private readonly SavedApiAddress _savedAddress;
    private readonly ApiIdentityChecker _identityChecker;
    private readonly ApiBuildChecker _buildChecker;
    private readonly IApiNetworkBrowser _networkBrowser;
    private readonly IShippedApiLauncher _shippedApiLauncher;
    private readonly ApiSearchSettings _searchSettings;
    private readonly ApiConnectionCheck _connectionCheck;

    public ApiDiscoveryState State => _searchState.State;

    public DiscoveredApi? Api => _searchState.Api;

    public DiscoveredApi? AnsweringApi => _searchState.AnsweringApi;

    /// <summary>
    /// The address the user typed in last time, as they type one ("192.168.1.20:36363"), when there is one.
    /// </summary>
    public string? SavedAddress => _savedAddress.SavedForTyping;

    /// <summary>
    /// <see cref="SavedAddress"/> as the Api's base address, when there is one.
    /// </summary>
    public Uri? SavedBaseUri => _savedAddress.SavedBaseUri;

    public DesktopApiDiscovery(
        ApiSearchState searchState,
        SavedApiAddress savedAddress,
        ApiIdentityChecker identityChecker,
        ApiBuildChecker buildChecker,
        IApiNetworkBrowser networkBrowser,
        IShippedApiLauncher shippedApiLauncher,
        ApiSearchSettings searchSettings,
        ApiConnectionCheck connectionCheck)
    {
        _searchState = searchState;
        _savedAddress = savedAddress;
        _identityChecker = identityChecker;
        _buildChecker = buildChecker;
        _networkBrowser = networkBrowser;
        _shippedApiLauncher = shippedApiLauncher;
        _searchSettings = searchSettings;
        _connectionCheck = connectionCheck;
    }

    public Task CheckConnectionAsync() =>
        _connectionCheck.CheckAsync(ApiIdentityChecker.DefaultTimeout);

    /// <summary>
    /// Look for the Api, and start the shipped one when no Api answers; ends with <see cref="ApiDiscoveryState.Found"/>, <see cref="ApiDiscoveryState.OtherVersion"/>
    ///  (only Apis of another build answered) or
    /// <see cref="ApiDiscoveryState.NotFound"/>.
    /// A search that still runs is overtaken and stops reporting.
    /// </summary>
    /// <exception cref="Exception">A step failed unexpectedly; the search ended as not found first.</exception>
    public Task SearchAsync() =>
        Task.Run(RunSearchAsync);

    /// <summary>
    /// Forget the address the user typed in, and search for the Api by itself again.
    /// </summary>
    /// <exception cref="Exception">A step of the search failed unexpectedly; see <see cref="SearchAsync"/>.</exception>
    public Task ForgetAddressAsync()
    {
        _savedAddress.Forget();

        return SearchAsync();
    }

    /// <summary>
    /// Use an address typed in by the user (for example "192.168.1.20" or "raspberrypi.local:36363"); a search that runs is overtaken.
    /// The address is remembered when it answers like the Api.
    /// Returns whether it did; an Api of another build did too, but is not used (<see cref="ApiDiscoveryState.OtherVersion"/>).
    /// </summary>
    public async Task<bool> UseAddressAsync(string address)
    {
        Uri? baseUri = await _savedAddress.TryUseAsync(address, _searchSettings.VerifyTimeout);
        if (baseUri is null)
            return false;

        ApiBuildMatch buildMatch = await _buildChecker.CompareAsync(baseUri, _searchSettings.VerifyTimeout);
        if (buildMatch == ApiBuildMatch.NoAnswer)
            return false;

        if (buildMatch == ApiBuildMatch.OtherBuild)
            _searchState.ReportOtherVersion(new DiscoveredApi(AppIdentity.Name, baseUri));
        else
            _searchState.ReportFound(new DiscoveredApi(AppIdentity.Name, baseUri));

        return true;
    }

    private async Task RunSearchAsync()
    {
        int searchId = _searchState.BeginSearch();
        SearchFindings findings = new SearchFindings();

        try
        {
            // An Api of another build is shown as such, so it gets updated, instead of the shipped one taking its place.
            if (!await FindRunningApiAsync(searchId, findings) && !findings.HasApiAnswered)
                await StartShippedApiAsync(searchId, findings);
        }
        finally
        {
            // Also when a step failed, so the search never stays on "searching".
            if (findings.SameBuildUri is Uri baseUri)
                _searchState.TryReportFound(searchId, new DiscoveredApi(AppIdentity.Name, baseUri));
            else if (findings.OtherBuildUri is Uri otherBuildUri)
                _searchState.TryReportOtherVersion(searchId, new DiscoveredApi(AppIdentity.Name, otherBuildUri));
            else
                _searchState.TryReportNotFound(searchId);
        }
    }

    // Returns whether an Api of the app's own build answered.
    // One of another build is passed over, so an old Api on another device, or an old tray program still running, does not keep the app from finding its own.
    private async Task<bool> FindRunningApiAsync(int searchId, SearchFindings findings)
    {
        if (await _savedAddress.FindSavedApiAsync(_searchSettings.VerifyTimeout) is Uri savedUri && await IsSameBuildAsync(savedUri, findings))
            return true;

        if (_searchState.IsCurrent(searchId) && await AnswersLikeApiAsync(_searchSettings.LocalBaseUri) && await IsSameBuildAsync(_searchSettings.LocalBaseUri, findings))
            return true;

        if (!_searchState.IsCurrent(searchId))
            return false;

        // A computer can advertise several addresses (a virtual adapter's among them), so each is tried.
        IReadOnlyList<Uri> advertisedUris = await _networkBrowser.BrowseAsync(_searchSettings.NetworkSearchTime, CancellationToken.None);
        foreach (Uri advertisedUri in advertisedUris)
        {
            if (_searchState.IsCurrent(searchId) && await AnswersLikeApiAsync(advertisedUri) && await IsSameBuildAsync(advertisedUri, findings))
                return true;
        }

        return false;
    }

    // Not when the search was overtaken: the user chose another Api.
    private async Task StartShippedApiAsync(int searchId, SearchFindings findings)
    {
        if (!_searchState.IsCurrent(searchId) || !_shippedApiLauncher.TryStart() || !_searchState.TryReportStarting(searchId))
            return;

        Stopwatch waited = Stopwatch.StartNew();
        while (waited.Elapsed < _searchSettings.StartTimeout && _searchState.IsCurrent(searchId))
        {
            if (await AnswersLikeApiAsync(_searchSettings.LocalBaseUri))
            {
                await IsSameBuildAsync(_searchSettings.LocalBaseUri, findings);
                return;
            }

            await Task.Delay(StartedApiPollInterval);
        }
    }

    // Notes what the Api at baseUri, which answered like the Api, is in findings; returns whether it is of the app's own build.
    private async Task<bool> IsSameBuildAsync(Uri baseUri, SearchFindings findings)
    {
        findings.HasApiAnswered = true;

        ApiBuildMatch buildMatch = await _buildChecker.CompareAsync(baseUri, _searchSettings.VerifyTimeout);
        if (buildMatch == ApiBuildMatch.OtherBuild)
            findings.OtherBuildUri ??= baseUri;

        if (buildMatch != ApiBuildMatch.SameBuild)
            return false;

        findings.SameBuildUri = baseUri;
        return true;
    }

    private Task<bool> AnswersLikeApiAsync(Uri baseUri) =>
        _identityChecker.IsApiAsync(baseUri, _searchSettings.VerifyTimeout);

    // What one search came across on its way.
    private sealed class SearchFindings
    {
        /// <summary>
        /// The Api of the app's own build that answered, which ends the search; null while none did.
        /// </summary>
        public Uri? SameBuildUri { get; set; }

        /// <summary>
        /// The first Api of another build that answered, for the update check when no Api of the app's own build does; null while none did.
        /// </summary>
        public Uri? OtherBuildUri { get; set; }

        /// <summary>
        /// Whether any Api answered, of any build (or one whose build is unknown), here or on another device, so the shipped one is not started.
        /// </summary>
        public bool HasApiAnswered { get; set; }
    }
}
