using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Updates.Tests;

/// <summary>
/// The update check asked again while the app runs (<see cref="UpdateCheckService.RecheckAsync"/>), which only says something when the answer changed.
/// </summary>
public sealed class UpdateRecheckTests : IDisposable
{
    private const string UpToDateJson = """{"lookup":"Found","release":{"tag":"v1.0","name":"v1.0","commit":"1111111111111111111111111111111111111111","pageUrl":"https://github.com/owner/suite/releases/tag/v1.0"},"apiBuild":"UpToDate","askedBuild":"UpToDate"}""";
    private const string NewerVersionJson = """{"lookup":"Found","release":{"tag":"v1.1","name":"v1.1","commit":"2222222222222222222222222222222222222222","pageUrl":"https://github.com/owner/suite/releases/tag/v1.1"},"apiBuild":"Outdated","askedBuild":"Outdated"}""";
    private const string UnreachableJson = """{"lookup":"Unreachable","apiBuild":"Unknown","askedBuild":"Unknown"}""";

    private readonly DiscoveredApi _api = new DiscoveredApi(AppIdentity.Name, new Uri("http://192.168.1.20:36363/"));
    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);
    private readonly FakeVersionServer _server = new FakeVersionServer { LatestVersionJson = UpToDateJson };
    private readonly List<UpdateState> _publishedStates = [];
    private readonly HttpClient _httpClient;
    private readonly UpdateCheckService _service;

    public UpdateRecheckTests()
    {
        _httpClient = new HttpClient(_server);
        _service = new UpdateCheckService(new AppBuild(), _eventBus, new FakeHttpClientFactory(_httpClient));
        _eventBus.Subscribe<UpdateStatusChanged>(change => _publishedStates.Add(change.Status.State));
    }

    public void Dispose()
    {
        _service.Dispose();
        _httpClient.Dispose();
    }

    [Fact]
    public async Task ANewReleaseIsToldWithoutSayingThatItChecks()
    {
        await _service.CheckAsync(_api);
        _server.LatestVersionJson = NewerVersionJson;

        await _service.RecheckAsync(_api);

        Assert.Equal([UpdateState.Checking, UpdateState.UpToDate, UpdateState.NewerVersion], _publishedStates);
        Assert.Equal("v1.1", _service.Status.Release?.Tag);
    }

    // What an app shows (also what went wrong with an update) belongs to the status, and goes away with a new one.
    [Fact]
    public async Task TheSameAnswerIsNotToldAgain()
    {
        _server.LatestVersionJson = NewerVersionJson;
        await _service.CheckAsync(_api);

        await _service.RecheckAsync(_api);

        Assert.Equal(2, _server.LatestVersionRequestCount);
        Assert.Equal([UpdateState.Checking, UpdateState.NewerVersion], _publishedStates);
    }

    // The mod server lists the files only once it has read the release's list of them.
    [Fact]
    public async Task FilesThatAreOfferedSinceAreTold()
    {
        _server.LatestVersionJson = NewerVersionJson;
        await _service.CheckAsync(_api);
        _server.LatestVersionJson = NewerVersionJson[..^1] + ""","files":{"android-arm64-and-x64":{"state":"NotDownloaded","size":10,"sha256":"aa"}}}""";

        await _service.RecheckAsync(_api);

        Assert.Equal([UpdateState.Checking, UpdateState.NewerVersion, UpdateState.NewerVersion], _publishedStates);
        Assert.Equal(["android-arm64-and-x64"], _service.Status.OfferedFileKinds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AReleaseThatWasFoundStaysKnownWhenItCannotBeAskedAgain(bool isModServerListening)
    {
        _server.LatestVersionJson = NewerVersionJson;
        await _service.CheckAsync(_api);
        _server.IsListening = isModServerListening;
        _server.LatestVersionJson = UnreachableJson;

        await _service.RecheckAsync(_api);

        Assert.Equal(UpdateState.NewerVersion, _service.Status.State);
        Assert.Equal([UpdateState.Checking, UpdateState.NewerVersion], _publishedStates);
    }

    [Fact]
    public async Task NothingIsAskedAgainWhileACheckRuns()
    {
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.LatestVersionHold = hold.Task;
        Task check = _service.CheckAsync(_api);

        await _service.RecheckAsync(_api);
        hold.SetResult();
        await check;

        Assert.Equal(1, _server.LatestVersionRequestCount);
        Assert.Equal([UpdateState.Checking, UpdateState.UpToDate], _publishedStates);
    }

    // The app found another mod server meanwhile: the answer of the one before no longer counts.
    [Fact]
    public async Task ACheckThatStartsMeanwhileOvertakesTheRecheck()
    {
        await _service.CheckAsync(_api);
        TaskCompletionSource hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _server.LatestVersionHold = hold.Task;
        _server.LatestVersionJson = NewerVersionJson;
        Task recheck = _service.RecheckAsync(_api);
        _server.LatestVersionHold = null;
        _server.LatestVersionJson = UpToDateJson;

        await _service.CheckAsync(_api);
        hold.SetResult();
        await recheck;

        Assert.Equal([UpdateState.Checking, UpdateState.UpToDate, UpdateState.Checking, UpdateState.UpToDate], _publishedStates);
    }
}
