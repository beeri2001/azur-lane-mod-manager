using System.Diagnostics.CodeAnalysis;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Discovery;

/// <summary>
/// Where an app's search for the Api stands, and the Api that answered it.
/// A new search, or a typed address, overtakes the running search; a finished or overtaken search's reports no longer count.
/// Every change is published as an <see cref="ApiDiscoveryStateChanged"/>, in order.
/// </summary>
public sealed class ApiSearchState
{
    private readonly IEventBus _eventBus;
    // Not held while the event's handlers run.
    private readonly Lock _lock = new Lock();
    private readonly Queue<ApiDiscoveryStateChanged> _changesToPublish = new Queue<ApiDiscoveryStateChanged>();
    private bool _isPublishing;
    private int _searchId;
    private ApiDiscoveryState _state = ApiDiscoveryState.NotStarted;
    private DiscoveredApi? _answeringApi;

    public ApiDiscoveryState State
    {
        get
        {
            lock (_lock)
                return _state;
        }
    }

    /// <summary>
    /// The Api to use, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/>; null in every other state.
    /// </summary>
    public DiscoveredApi? Api
    {
        get
        {
            lock (_lock)
                return _state == ApiDiscoveryState.Found ? _answeringApi : null;
        }
    }

    /// <summary>
    /// The Api that answered, when <see cref="State"/> is <see cref="ApiDiscoveryState.Found"/> or <see cref="ApiDiscoveryState.OtherVersion"/>; null in every other state.
    /// One of another build is only for the routes that stay the same in every version (the update check), never to use.
    /// </summary>
    public DiscoveredApi? AnsweringApi
    {
        get
        {
            lock (_lock)
                return _answeringApi;
        }
    }

    public ApiSearchState(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    /// <summary>
    /// A new search starts (<see cref="ApiDiscoveryState.Searching"/>); returns its id, which the search reports with.
    /// </summary>
    public int BeginSearch()
    {
        int searchId;

        lock (_lock)
        {
            _searchId++;
            searchId = _searchId;
            Change(ApiDiscoveryState.Searching, null);
        }

        PublishChanges();
        return searchId;
    }

    /// <summary>
    /// Whether the search <paramref name="searchId"/> still runs: it was not overtaken, and has not found the Api or given up.
    /// </summary>
    public bool IsCurrent(int searchId)
    {
        lock (_lock)
            return searchId == _searchId;
    }

    /// <summary>
    /// The search <paramref name="searchId"/> found <paramref name="api"/>, which finishes it.
    /// Returns false when the search was no longer current, so the answer did not count.
    /// </summary>
    public bool TryReportFound(int searchId, DiscoveredApi api) =>
        TryReport(searchId, ApiDiscoveryState.Found, api, finishes: true);

    /// <summary>
    /// The search <paramref name="searchId"/> started an Api and waits for it (<see cref="ApiDiscoveryState.Starting"/>).
    /// Returns false when the search was no longer current, so nothing changed.
    /// </summary>
    public bool TryReportStarting(int searchId) =>
        TryReport(searchId, ApiDiscoveryState.Starting, null, finishes: false);

    /// <summary>
    /// The search <paramref name="searchId"/> gave up (<see cref="ApiDiscoveryState.NotFound"/>), which finishes it.
    /// Returns false when the search was no longer current, so nothing changed.
    /// </summary>
    public bool TryReportNotFound(int searchId) =>
        TryReport(searchId, ApiDiscoveryState.NotFound, null, finishes: true);

    /// <summary>
    /// The search <paramref name="searchId"/> may not reach the local network (<see cref="ApiDiscoveryState.PermissionRequired"/>), which finishes it.
    /// Returns false when the search was no longer current, so nothing changed.
    /// </summary>
    public bool TryReportPermissionRequired(int searchId) =>
        TryReport(searchId, ApiDiscoveryState.PermissionRequired, null, finishes: true);

    /// <summary>
    /// The search <paramref name="searchId"/> found only <paramref name="otherBuildApi"/>, an Api of another build (<see cref="ApiDiscoveryState.OtherVersion"/>),
    ///  which finishes it; there is no Api to use, and <paramref name="otherBuildApi"/> is the <see cref="AnsweringApi"/>.
    /// Returns false when the search was no longer current, so nothing changed.
    /// </summary>
    public bool TryReportOtherVersion(int searchId, DiscoveredApi otherBuildApi) =>
        TryReport(searchId, ApiDiscoveryState.OtherVersion, otherBuildApi, finishes: true);

    /// <summary>
    /// <paramref name="otherBuildApi"/>, an Api of another build, was found outside a search (an address the user typed in); a search that runs is overtaken.
    /// </summary>
    public void ReportOtherVersion(DiscoveredApi otherBuildApi) =>
        ReportOutsideSearch(ApiDiscoveryState.OtherVersion, otherBuildApi);

    /// <summary>
    /// <paramref name="api"/> was found outside a search (an address the user typed in); a search that runs is overtaken.
    /// </summary>
    public void ReportFound(DiscoveredApi api) =>
        ReportOutsideSearch(ApiDiscoveryState.Found, api);

    /// <summary>
    /// A request to <paramref name="requestUri"/> could not connect; when that is the found Api's address, the Api is lost (<see cref="ApiDiscoveryState.NotFound"/>),
    ///  and <paramref name="lostApi"/> is the Api that was lost.
    /// Returns false when nothing changed: no Api was found (a search may run), the request went to another address, or the Api was lost already.
    /// </summary>
    public bool TryReportLost(Uri requestUri, [NotNullWhen(true)] out DiscoveredApi? lostApi)
    {
        lock (_lock)
        {
            lostApi = _answeringApi;
            if (_state != ApiDiscoveryState.Found || lostApi is null || !lostApi.BaseUri.IsBaseOf(requestUri))
            {
                lostApi = null;
                return false;
            }

            Change(ApiDiscoveryState.NotFound, null);
        }

        PublishChanges();
        return true;
    }

    /// <summary>
    /// <paramref name="otherBuildApi"/>, the Api of another build that answered (<see cref="ApiDiscoveryState.OtherVersion"/>), is now of the app's own build, so it is found
    ///  (<see cref="ApiDiscoveryState.Found"/>): it was updated while the app ran.
    /// Returns false when nothing changed: the answer is no longer <paramref name="otherBuildApi"/>, for example because a search began.
    /// </summary>
    public bool TryReportSameBuild(DiscoveredApi otherBuildApi) =>
        TryReportBuildChange(otherBuildApi, ApiDiscoveryState.OtherVersion, ApiDiscoveryState.Found);

    /// <summary>
    /// <paramref name="foundApi"/>, the Api that was found (<see cref="ApiDiscoveryState.Found"/>), is now of another build, so it is no longer used
    ///  (<see cref="ApiDiscoveryState.OtherVersion"/>): it was updated while the app ran.
    /// Returns false when nothing changed: <paramref name="foundApi"/> is no longer the found Api, for example because a search began.
    /// </summary>
    public bool TryReportOtherBuild(DiscoveredApi foundApi) =>
        TryReportBuildChange(foundApi, ApiDiscoveryState.Found, ApiDiscoveryState.OtherVersion);

    private void ReportOutsideSearch(ApiDiscoveryState state, DiscoveredApi? answeringApi)
    {
        lock (_lock)
        {
            _searchId++;
            Change(state, answeringApi);
        }

        PublishChanges();
    }

    // The Api that answered stays the same one, but the search now stands as its new build says.
    private bool TryReportBuildChange(DiscoveredApi api, ApiDiscoveryState from, ApiDiscoveryState to)
    {
        lock (_lock)
        {
            if (_state != from || !ReferenceEquals(_answeringApi, api))
                return false;

            Change(to, api);
        }

        PublishChanges();
        return true;
    }

    private bool TryReport(int searchId, ApiDiscoveryState state, DiscoveredApi? answeringApi, bool finishes)
    {
        lock (_lock)
        {
            if (searchId != _searchId)
                return false;

            if (finishes)
                _searchId++;

            Change(state, answeringApi);
        }

        PublishChanges();
        return true;
    }

    // The caller holds the lock, so changes are queued in order.
    private void Change(ApiDiscoveryState state, DiscoveredApi? answeringApi)
    {
        _state = state;
        _answeringApi = answeringApi;
        _changesToPublish.Enqueue(new ApiDiscoveryStateChanged(state, answeringApi));
    }

    // One caller at a time publishes the queue; another caller leaves its change to that one.
    private void PublishChanges()
    {
        lock (_lock)
        {
            if (_isPublishing)
                return;

            _isPublishing = true;
        }

        while (TryTakeChange() is ApiDiscoveryStateChanged change)
            _eventBus.Publish(change);
    }

    // Ends the publishing, under the lock, once the queue is empty.
    private ApiDiscoveryStateChanged? TryTakeChange()
    {
        lock (_lock)
        {
            if (_changesToPublish.TryDequeue(out ApiDiscoveryStateChanged? change))
                return change;

            _isPublishing = false;
            return null;
        }
    }
}
