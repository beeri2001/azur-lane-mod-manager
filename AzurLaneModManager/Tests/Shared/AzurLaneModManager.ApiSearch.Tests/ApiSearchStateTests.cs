using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Discovery;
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
        DiscoveredApi first = CreateApi("http://192.168.1.20:36363/");
        int searchId = _searchState.BeginSearch();

        Assert.True(_searchState.TryReportFound(searchId, first));
        Assert.False(_searchState.TryReportFound(searchId, CreateApi("http://192.168.1.21:36363/")));
        Assert.False(_searchState.TryReportNotFound(searchId));

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Same(first, _searchState.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found], GetPublishedStates());
    }

    [Fact]
    public void ASearchThatFoundOnlyAnotherBuildEndsWithoutAnApi()
    {
        int searchId = _searchState.BeginSearch();

        Assert.True(_searchState.TryReportOtherVersion(searchId, CreateApi("http://192.168.1.21:36363/")));
        Assert.False(_searchState.TryReportFound(searchId, CreateApi("http://192.168.1.20:36363/")));

        Assert.Equal(ApiDiscoveryState.OtherVersion, _searchState.State);
        Assert.Null(_searchState.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.OtherVersion], GetPublishedStates());
    }

    // The routes an update needs stay the same in every version, so the update check may still ask it.
    [Fact]
    public void AnApiOfAnotherBuildIsTheAnsweringApiButNotTheOneToUse()
    {
        DiscoveredApi otherBuild = CreateApi("http://192.168.1.21:36363/");
        int searchId = _searchState.BeginSearch();

        _searchState.TryReportOtherVersion(searchId, otherBuild);

        ApiDiscoveryStateChanged change = GetPublishedChanges()[^1];
        Assert.Same(otherBuild, _searchState.AnsweringApi);
        Assert.Null(_searchState.Api);
        Assert.Same(otherBuild, change.AnsweringApi);
        Assert.Null(change.Api);
    }

    [Fact]
    public void AFoundApiIsBothTheAnsweringApiAndTheOneToUse()
    {
        DiscoveredApi found = CreateApi("http://192.168.1.20:36363/");

        _searchState.ReportFound(found);

        ApiDiscoveryStateChanged change = GetPublishedChanges()[^1];
        Assert.Same(found, _searchState.AnsweringApi);
        Assert.Same(found, _searchState.Api);
        Assert.Same(found, change.AnsweringApi);
        Assert.Same(found, change.Api);
    }

    [Fact]
    public void ASearchWithoutPermissionForTheLocalNetworkEndsAsPermissionRequired()
    {
        int searchId = _searchState.BeginSearch();

        Assert.True(_searchState.TryReportPermissionRequired(searchId));
        Assert.False(_searchState.TryReportNotFound(searchId));

        Assert.False(_searchState.IsCurrent(searchId));
        Assert.Equal(ApiDiscoveryState.PermissionRequired, _searchState.State);
        Assert.Null(_searchState.Api);
        Assert.Null(_searchState.AnsweringApi);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.PermissionRequired], GetPublishedStates());
    }

    // A saved address outside the local network (a VPN) answers without the permission.
    [Fact]
    public void AnApiThatAnsweredWithoutThePermissionStaysFound()
    {
        int searchId = _searchState.BeginSearch();
        _searchState.TryReportFound(searchId, CreateApi("http://100.64.0.20:36363/"));

        Assert.False(_searchState.TryReportPermissionRequired(searchId));

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found], GetPublishedStates());
    }

    [Fact]
    public void ASearchAfterThePermissionWasGivenCanFindTheApi()
    {
        _searchState.TryReportPermissionRequired(_searchState.BeginSearch());

        int searchId = _searchState.BeginSearch();

        Assert.Equal(ApiDiscoveryState.Searching, _searchState.State);
        Assert.True(_searchState.TryReportFound(searchId, CreateApi("http://192.168.1.20:36363/")));
        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
    }

    [Fact]
    public void ANewSearchForgetsTheApiOfAnotherBuild()
    {
        _searchState.ReportOtherVersion(CreateApi("http://192.168.1.21:36363/"));

        _searchState.BeginSearch();

        Assert.Null(_searchState.AnsweringApi);
    }

    [Fact]
    public void ATypedAddressOvertakesTheSearch()
    {
        DiscoveredApi typed = CreateApi("http://raspberrypi.local:36363/");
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

        Assert.False(_searchState.TryReportFound(firstSearchId, CreateApi("http://192.168.1.20:36363/")));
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
        Assert.False(_searchState.TryReportFound(searchId, CreateApi("http://192.168.1.20:36363/")));

        Assert.False(_searchState.IsCurrent(searchId));
        Assert.Equal(ApiDiscoveryState.NotFound, _searchState.State);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.NotFound], GetPublishedStates());
    }

    [Fact]
    public void PublishesTheApiWithTheStateItBelongsTo()
    {
        DiscoveredApi api = CreateApi("http://192.168.1.20:36363/");
        int searchId = _searchState.BeginSearch();

        _searchState.TryReportFound(searchId, api);

        ApiDiscoveryStateChanged change = GetPublishedChanges()[^1];
        Assert.Equal(ApiDiscoveryState.Found, change.State);
        Assert.Same(api, change.Api);
    }

    [Fact]
    public void AFoundApiThatCannotBeReachedIsLost()
    {
        DiscoveredApi api = FindApi("http://127.0.0.1:36363/");

        Assert.True(_searchState.TryReportLost(new Uri("http://127.0.0.1:36363/mods"), out DiscoveredApi? lostApi));

        Assert.Same(api, lostApi);
        Assert.Equal(ApiDiscoveryState.NotFound, _searchState.State);
        Assert.Null(_searchState.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found, ApiDiscoveryState.NotFound], GetPublishedStates());
    }

    [Fact]
    public void AnotherAddressThatCannotBeReachedLosesNothing()
    {
        DiscoveredApi api = FindApi("http://127.0.0.1:36364/");

        Assert.False(_searchState.TryReportLost(new Uri("http://127.0.0.1:36363/mods"), out _));

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Same(api, _searchState.Api);
    }

    [Fact]
    public void ALostApiIsLostOnlyOnce()
    {
        FindApi("http://127.0.0.1:36363/");

        Assert.True(_searchState.TryReportLost(new Uri("http://127.0.0.1:36363/mods"), out _));
        Assert.False(_searchState.TryReportLost(new Uri("http://127.0.0.1:36363/ships"), out _));

        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found, ApiDiscoveryState.NotFound], GetPublishedStates());
    }

    [Fact]
    public void NothingIsLostWhileSearching()
    {
        int searchId = _searchState.BeginSearch();

        Assert.False(_searchState.TryReportLost(new Uri("http://127.0.0.1:36363/mods"), out _));

        Assert.Equal(ApiDiscoveryState.Searching, _searchState.State);
        Assert.True(_searchState.IsCurrent(searchId));
    }

    // The mod server was updated while the app ran.
    [Fact]
    public void AnApiOfAnotherBuildThatIsNowOfTheAppsOwnIsFound()
    {
        DiscoveredApi otherBuild = CreateApi("http://192.168.1.21:36363/");
        int searchId = _searchState.BeginSearch();
        _searchState.TryReportOtherVersion(searchId, otherBuild);

        Assert.True(_searchState.TryReportSameBuild(otherBuild));

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Same(otherBuild, _searchState.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.OtherVersion, ApiDiscoveryState.Found], GetPublishedStates());
    }

    [Fact]
    public void AnApiOfAnotherBuildThatIsNoLongerTheAnswerIsNotFound()
    {
        DiscoveredApi otherBuild = CreateApi("http://192.168.1.21:36363/");
        int searchId = _searchState.BeginSearch();
        _searchState.TryReportOtherVersion(searchId, otherBuild);
        int newSearchId = _searchState.BeginSearch();

        Assert.False(_searchState.TryReportSameBuild(otherBuild));
        _searchState.TryReportOtherVersion(newSearchId, CreateApi("http://192.168.1.22:36363/"));
        Assert.False(_searchState.TryReportSameBuild(otherBuild));

        Assert.Equal(ApiDiscoveryState.OtherVersion, _searchState.State);
        Assert.Null(_searchState.Api);
    }

    [Fact]
    public void AFoundApiThatBecameAnotherBuildIsTheOtherVersion()
    {
        DiscoveredApi api = FindApi("http://192.168.1.20:36363/");

        Assert.True(_searchState.TryReportOtherBuild(api));

        Assert.Equal(ApiDiscoveryState.OtherVersion, _searchState.State);
        Assert.Null(_searchState.Api);
        Assert.Same(api, _searchState.AnsweringApi);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found, ApiDiscoveryState.OtherVersion], GetPublishedStates());
    }

    [Fact]
    public void AnApiThatIsNoLongerTheFoundOneDoesNotBecomeTheOtherVersion()
    {
        DiscoveredApi api = FindApi("http://192.168.1.20:36363/");
        _searchState.BeginSearch();

        Assert.False(_searchState.TryReportOtherBuild(api));
        Assert.Equal(ApiDiscoveryState.Searching, _searchState.State);

        DiscoveredApi newApi = FindApi("http://192.168.1.22:36363/");
        Assert.False(_searchState.TryReportOtherBuild(api));

        Assert.Same(newApi, _searchState.Api);
    }

    private DiscoveredApi FindApi(string baseUri)
    {
        DiscoveredApi api = CreateApi(baseUri);
        int searchId = _searchState.BeginSearch();
        _searchState.TryReportFound(searchId, api);

        return api;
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
