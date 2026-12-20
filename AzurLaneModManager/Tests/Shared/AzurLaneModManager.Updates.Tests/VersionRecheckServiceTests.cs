using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Updates.Tests;

public sealed class VersionRecheckServiceTests : IDisposable
{
    private const string NewerVersionJson = """{"lookup":"Found","release":{"tag":"v1.1","name":"v1.1","commit":"2222222222222222222222222222222222222222","pageUrl":"https://github.com/owner/suite/releases/tag/v1.1"},"apiBuild":"Outdated","askedBuild":"Outdated"}""";

    private readonly DiscoveredApi _api = new DiscoveredApi(AppIdentity.Name, new Uri("http://192.168.1.20:36363/"));
    private readonly FakeVersionServer _server = new FakeVersionServer();
    private readonly ApiSearchState _searchState;
    private readonly HttpClient _httpClient;
    private readonly UpdateCheckService _updateCheckService;
    private readonly VersionRecheckService _service;

    public VersionRecheckServiceTests()
    {
        EventBus eventBus = new EventBus(null, exception => throw exception);
        _httpClient = new HttpClient(_server);
        FakeHttpClientFactory httpClientFactory = new FakeHttpClientFactory(_httpClient);
        _searchState = new ApiSearchState(eventBus);
        _updateCheckService = new UpdateCheckService(new AppBuild(), eventBus, httpClientFactory);
        _service = new VersionRecheckService(
            _searchState,
            new ApiBuildRecheck(_searchState, new ApiIdentityChecker(httpClientFactory), new ApiBuildChecker(new AppBuild(), httpClientFactory)),
            _updateCheckService,
            new ThrowingErrorReporter());
    }

    public void Dispose()
    {
        _updateCheckService.Dispose();
        _httpClient.Dispose();
    }

    [Fact]
    public async Task HearsOfANewRelease()
    {
        _searchState.ReportFound(_api);
        _server.LatestVersionJson = NewerVersionJson;

        await _service.RecheckAsync();

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Equal(UpdateState.NewerVersion, _updateCheckService.Status.State);
    }

    [Fact]
    public async Task AModServerThatBecameAnotherBuildIsTheOtherVersion()
    {
        _searchState.ReportFound(_api);
        _server.BuildCommit = FakeVersionServer.OtherCommit;

        await _service.RecheckAsync();

        Assert.Equal(ApiDiscoveryState.OtherVersion, _searchState.State);
    }

    // The phone's Wi-Fi may not be back yet when the user returns to the app, and a busy mod server may answer too late: neither loses it.
    [Fact]
    public async Task AModServerThatDoesNotAnswerStaysFoundWithWhatItSaidLast()
    {
        _server.LatestVersionJson = NewerVersionJson;
        _searchState.ReportFound(_api);
        await _service.RecheckAsync();
        _server.IsListening = false;

        await _service.RecheckAsync();

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Equal(UpdateState.NewerVersion, _updateCheckService.Status.State);
    }

    [Fact]
    public async Task NothingIsAskedWithoutAModServer()
    {
        await _service.RecheckAsync();

        Assert.Equal(ApiDiscoveryState.NotStarted, _searchState.State);
        Assert.Equal(0, _server.LatestVersionRequestCount);
    }

    // A page that opens and the window that comes to the front can ask at the same time.
    [Fact]
    public async Task OneRunsAtATimeAndAnotherCanRunAfterIt()
    {
        _searchState.ReportFound(_api);
        int requestCount = _server.LatestVersionRequestCount;
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.LatestVersionHold = hold.Task;

        Task first = _service.RecheckAsync();
        await _service.RecheckAsync();
        Assert.Equal(requestCount + 1, _server.LatestVersionRequestCount);

        hold.SetResult();
        await first;
        await _service.RecheckAsync();

        Assert.Equal(requestCount + 2, _server.LatestVersionRequestCount);
    }

    private sealed class ThrowingErrorReporter : IErrorReporter
    {
        public void Report(Exception exception, string what) =>
            throw new InvalidOperationException(what, exception);
    }
}
