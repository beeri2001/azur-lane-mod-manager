using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Tests;

public sealed class ApiSearchStateTests
{
    private readonly Lock _changesLock = new Lock();
    private readonly List<ApiDiscoveryStateChanged> _publishedChanges = [];
    private readonly ApiSearchState _searchState;

    public ApiSearchStateTests()
    {
        EventBus eventBus = new EventBus(null, exception => throw exception);
        eventBus.Subscribe<ApiDiscoveryStateChanged>(RecordChange);

        _searchState = new ApiSearchState(eventBus);
    }

    [Fact]
    public void ASearchThatFoundTheApiIgnoresTheAnswersAfterIt()
    {
        DiscoveredApi first = CreateApi("http://192.168.1.20:5050/");
        int searchId = _searchState.BeginSearch();

        Assert.True(_searchState.TryReportFound(searchId, first));
        Assert.False(_searchState.TryReportFound(searchId, CreateApi("http://192.168.1.21:5050/")));
        Assert.False(_searchState.TryReportNotFound(searchId));

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Same(first, _searchState.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found], GetPublishedStates());
    }

    [Fact]
    public void ASearchThatFoundOnlyAnotherBuildEndsWithoutAnApi()
    {
        int searchId = _searchState.BeginSearch();

        Assert.True(_searchState.TryReportOtherVersion(searchId));
        Assert.False(_searchState.TryReportFound(searchId, CreateApi("http://192.168.1.20:5050/")));

        Assert.Equal(ApiDiscoveryState.OtherVersion, _searchState.State);
        Assert.Null(_searchState.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.OtherVersion], GetPublishedStates());
    }

    [Fact]
    public void ATypedAddressOvertakesTheSearch()
    {
        DiscoveredApi typed = CreateApi("http://raspberrypi.local:5050/");
        int searchId = _searchState.BeginSearch();

        _searchState.ReportFound(typed);

        Assert.False(_searchState.IsCurrent(searchId));
        Assert.False(_searchState.TryReportNotFound(searchId));
        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Same(typed, _searchState.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found], GetPublishedStates());
    }

    [Fact]
    public void ANewSearchOvertakesTheOneBefore()
    {
        int firstSearchId = _searchState.BeginSearch();
        int secondSearchId = _searchState.BeginSearch();

        Assert.False(_searchState.TryReportFound(firstSearchId, CreateApi("http://192.168.1.20:5050/")));
        Assert.True(_searchState.TryReportStarting(secondSearchId));

        Assert.True(_searchState.IsCurrent(secondSearchId));
        Assert.Equal(ApiDiscoveryState.Starting, _searchState.State);
        Assert.Null(_searchState.Api);
    }

    [Fact]
    public void ASearchThatGaveUpIgnoresALateAnswer()
    {
        int searchId = _searchState.BeginSearch();

        Assert.True(_searchState.TryReportNotFound(searchId));
        Assert.False(_searchState.TryReportFound(searchId, CreateApi("http://192.168.1.20:5050/")));

        Assert.False(_searchState.IsCurrent(searchId));
        Assert.Equal(ApiDiscoveryState.NotFound, _searchState.State);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.NotFound], GetPublishedStates());
    }

    [Fact]
    public void PublishesTheApiWithTheStateItBelongsTo()
    {
        DiscoveredApi api = CreateApi("http://192.168.1.20:5050/");
        int searchId = _searchState.BeginSearch();

        _searchState.TryReportFound(searchId, api);

        ApiDiscoveryStateChanged change = GetPublishedChanges()[^1];
        Assert.Equal(ApiDiscoveryState.Found, change.State);
        Assert.Same(api, change.Api);
    }

    private static DiscoveredApi CreateApi(string baseUri) =>
        new DiscoveredApi(AppIdentity.Name, new Uri(baseUri));

    private void RecordChange(ApiDiscoveryStateChanged change)
    {
        lock (_changesLock)
            _publishedChanges.Add(change);
    }

    private List<ApiDiscoveryStateChanged> GetPublishedChanges()
    {
        lock (_changesLock)
            return _publishedChanges.ToList();
    }

    private List<ApiDiscoveryState> GetPublishedStates()
    {
        IEnumerable<ApiDiscoveryState> query =
            from change in GetPublishedChanges()
            select change.State;

        return query.ToList();
    }
}
