using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Connection;

/// <summary>
/// Asks the found Api whether it is still there, for a page that shows the connection (the settings) or before a change the user waits for (the favourites): when it no
///  longer answers like the Api (nothing listens, another program answers, or no answer in time), the Api is lost
///  (<see cref="ApiSearchState.TryReportLost(Uri, out DiscoveredApi)"/>) and <see cref="ApiConnectionLost"/> is published, so the app searches again.
/// A check that is not done within its quiet period says that it checks (<see cref="ApiConnectionCheckChanged"/>), so the apps show it; one answered sooner (an Api
///  on the local network answers within milliseconds) says nothing, so the card does not flicker.
/// Nothing is asked while no Api is found.
/// </summary>
public sealed class ApiConnectionCheck
{
    private static readonly TimeSpan DefaultQuietPeriod = TimeSpan.FromMilliseconds(100);

    private readonly ApiSearchState _searchState;
    private readonly ApiIdentityChecker _identityChecker;
    private readonly IEventBus _eventBus;
    private readonly TimeSpan _quietPeriod;

    /// <param name="searchState">The app's search, whose found Api is checked.</param>
    /// <param name="identityChecker">Asks the Api.</param>
    /// <param name="eventBus">Where a check that shows and a loss are published.</param>
    /// <param name="quietPeriod">How long a check runs before it says so; 100 ms when not given.</param>
    public ApiConnectionCheck(ApiSearchState searchState, ApiIdentityChecker identityChecker, IEventBus eventBus, TimeSpan? quietPeriod = null)
    {
        _searchState = searchState;
        _identityChecker = identityChecker;
        _eventBus = eventBus;
        _quietPeriod = quietPeriod ?? DefaultQuietPeriod;
    }

    /// <summary>
    /// Ask the found Api, waiting at most <paramref name="timeout"/> for its answer.
    /// </summary>
    public async Task CheckAsync(TimeSpan timeout)
    {
        if (_searchState.Api is not DiscoveredApi api)
            return;

        Task<bool> answer = _identityChecker.IsApiAsync(api.BaseUri, timeout);
        bool isShown = await Task.WhenAny(answer, Task.Delay(_quietPeriod)) != answer;
        if (isShown)
            _eventBus.Publish(new ApiConnectionCheckChanged(isChecking: true));

        // The loss is published before the check ends, so a card goes from checking straight to searching.
        // The end is said also when the check fails unexpectedly, so no card keeps showing that it checks.
        try
        {
            if (!await answer && _searchState.TryReportLost(api.BaseUri, out DiscoveredApi? lostApi))
                _eventBus.Publish(new ApiConnectionLost(lostApi));
        }
        finally
        {
            if (isShown)
                _eventBus.Publish(new ApiConnectionCheckChanged(isChecking: false));
        }
    }
}
