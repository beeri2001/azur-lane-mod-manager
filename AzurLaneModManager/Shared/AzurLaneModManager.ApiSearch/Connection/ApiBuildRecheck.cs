using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;

namespace AzurLaneModManager.ApiSearch.Connection;

/// <summary>
/// Asks the Api that answered the search again which build it is, as the mod server can be updated while an app runs: a found one that became another build is no longer
///  used (<see cref="ApiSearchState.TryReportOtherBuild"/>), and one of another build that became the app's own is (<see cref="ApiSearchState.TryReportSameBuild"/>).
/// No answer changes nothing: losing the Api is the <see cref="ApiConnectionCheck"/>'s work.
/// </summary>
public sealed class ApiBuildRecheck
{
    private readonly ApiSearchState _searchState;
    private readonly ApiIdentityChecker _identityChecker;
    private readonly ApiBuildChecker _buildChecker;

    public ApiBuildRecheck(ApiSearchState searchState, ApiIdentityChecker identityChecker, ApiBuildChecker buildChecker)
    {
        _searchState = searchState;
        _identityChecker = identityChecker;
        _buildChecker = buildChecker;
    }

    /// <summary>
    /// Ask the Api that answered, waiting at most <paramref name="timeout"/> for each of its answers; nothing is asked when none did.
    /// </summary>
    public async Task CheckAsync(TimeSpan timeout)
    {
        if (_searchState.AnsweringApi is not DiscoveredApi api)
            return;

        // A program that is not the Api could take the port while the mod server is updated, and its answer would count as another build.
        if (!await _identityChecker.IsApiAsync(api.BaseUri, timeout))
            return;

        // Each report only counts in the state it is for, so an Api whose build did not change stays as it is.
        ApiBuildMatch buildMatch = await _buildChecker.CompareAsync(api.BaseUri, timeout);
        if (buildMatch == ApiBuildMatch.OtherBuild)
            _searchState.TryReportOtherBuild(api);
        else if (buildMatch == ApiBuildMatch.SameBuild)
            _searchState.TryReportSameBuild(api);
    }
}
