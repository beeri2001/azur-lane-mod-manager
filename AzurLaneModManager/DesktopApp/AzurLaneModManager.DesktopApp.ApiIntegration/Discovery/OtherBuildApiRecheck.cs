using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

/// <summary>
/// Asks an Api of another build which build it is, again and again, while the search still ended with it (<see cref="ApiDiscoveryState.OtherVersion"/>), and uses it once it
///  is of the app's own build (<see cref="ApiSearchState.TryReportSameBuild"/>).
/// That happens when the mod server was updated while the app ran, or when a new desktop app started while its old mod server still ran.
/// An Api that does not answer is asked again too: it is being updated, or restarts.
/// </summary>
public sealed class OtherBuildApiRecheck
{
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(5);

    private readonly ApiSearchState _searchState;
    private readonly ApiIdentityChecker _identityChecker;
    private readonly ApiBuildChecker _buildChecker;
    private readonly ApiSearchSettings _searchSettings;
    private readonly TimeSpan _interval;

    /// <param name="searchState">The app's search, which ended with the Api of another build.</param>
    /// <param name="identityChecker">Asks whether the address still answers like the Api, as the search does before it asks for the build.</param>
    /// <param name="buildChecker">Asks the Api which build it is.</param>
    /// <param name="searchSettings">How long the Api gets to answer.</param>
    /// <param name="interval">How long the recheck waits before each question; 5 seconds when not given.</param>
    public OtherBuildApiRecheck(
        ApiSearchState searchState,
        ApiIdentityChecker identityChecker,
        ApiBuildChecker buildChecker,
        ApiSearchSettings searchSettings,
        TimeSpan? interval = null)
    {
        _searchState = searchState;
        _identityChecker = identityChecker;
        _buildChecker = buildChecker;
        _searchSettings = searchSettings;
        _interval = interval ?? DefaultInterval;
    }

    /// <summary>
    /// Asks <paramref name="otherBuildApi"/> until it is of the app's own build, and then uses it; returns early when the search no longer ended with it.
    /// </summary>
    public async Task RecheckAsync(DiscoveredApi otherBuildApi)
    {
        while (true)
        {
            await Task.Delay(_interval);
            if (!ReferenceEquals(_searchState.AnsweringApi, otherBuildApi))
                return;

            // A program that is not the Api could take the port while the mod server is updated, and a build that does not know its commit counts as the same.
            if (!await _identityChecker.IsApiAsync(otherBuildApi.BaseUri, _searchSettings.VerifyTimeout))
                continue;

            if (await _buildChecker.CompareAsync(otherBuildApi.BaseUri, _searchSettings.VerifyTimeout) == ApiBuildMatch.SameBuild)
            {
                _searchState.TryReportSameBuild(otherBuildApi);
                return;
            }
        }
    }
}
