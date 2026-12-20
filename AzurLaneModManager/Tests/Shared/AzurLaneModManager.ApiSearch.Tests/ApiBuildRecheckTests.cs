using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ApiSearch.Tests;

public sealed class ApiBuildRecheckTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    private readonly DiscoveredApi _api = new DiscoveredApi(AppIdentity.Name, new Uri("http://192.168.1.20:36363/"));
    private readonly FakeVersionServer _server = new FakeVersionServer();
    private readonly ApiSearchState _searchState = new ApiSearchState(new EventBus(null, exception => throw exception));
    private readonly HttpClient _httpClient;
    private readonly ApiBuildRecheck _recheck;

    public ApiBuildRecheckTests()
    {
        _httpClient = new HttpClient(_server);
        FakeHttpClientFactory httpClientFactory = new FakeHttpClientFactory(_httpClient);
        _recheck = new ApiBuildRecheck(_searchState, new ApiIdentityChecker(httpClientFactory), new ApiBuildChecker(new AppBuild(), httpClientFactory));
    }

    public void Dispose() =>
        _httpClient.Dispose();

    // The mod server was updated while the app ran.
    [Fact]
    public async Task AFoundApiThatBecameAnotherBuildIsTheOtherVersion()
    {
        _searchState.ReportFound(_api);
        _server.BuildCommit = FakeVersionServer.OtherCommit;

        await _recheck.CheckAsync(Timeout);

        Assert.Equal(ApiDiscoveryState.OtherVersion, _searchState.State);
        Assert.Null(_searchState.Api);
        Assert.Same(_api, _searchState.AnsweringApi);
    }

    [Fact]
    public async Task AnApiOfAnotherBuildThatBecameTheAppsOwnIsFound()
    {
        _searchState.ReportOtherVersion(_api);

        await _recheck.CheckAsync(Timeout);

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Same(_api, _searchState.Api);
    }

    [Fact]
    public async Task AFoundApiOfTheSameBuildStaysFound()
    {
        _searchState.ReportFound(_api);

        await _recheck.CheckAsync(Timeout);

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
    }

    [Fact]
    public async Task AnApiStillOfAnotherBuildStaysTheOtherVersion()
    {
        _searchState.ReportOtherVersion(_api);
        _server.BuildCommit = FakeVersionServer.OtherCommit;

        await _recheck.CheckAsync(Timeout);

        Assert.Equal(ApiDiscoveryState.OtherVersion, _searchState.State);
    }

    // Losing the Api is the connection check's work.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NoAnswerChangesNothing(bool isFound)
    {
        if (isFound)
            _searchState.ReportFound(_api);
        else
            _searchState.ReportOtherVersion(_api);
        ApiDiscoveryState stateBefore = _searchState.State;
        _server.IsListening = false;

        await _recheck.CheckAsync(Timeout);

        Assert.Equal(stateBefore, _searchState.State);
    }

    // It could take the port while the mod server is updated; its answer says nothing about the mod server's build.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnotherProgramOnTheAddressChangesNothing(bool isFound)
    {
        if (isFound)
            _searchState.ReportFound(_api);
        else
            _searchState.ReportOtherVersion(_api);
        ApiDiscoveryState stateBefore = _searchState.State;
        _server.Identity = "Some other program";
        _server.BuildCommit = isFound ? FakeVersionServer.OtherCommit : new AppBuild().Commit;

        await _recheck.CheckAsync(Timeout);

        Assert.Equal(stateBefore, _searchState.State);
    }

    [Fact]
    public async Task NothingIsAskedWhileASearchRuns()
    {
        _searchState.BeginSearch();

        await _recheck.CheckAsync(Timeout);

        Assert.Equal(ApiDiscoveryState.Searching, _searchState.State);
    }
}
