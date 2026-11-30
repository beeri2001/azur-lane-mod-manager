using System.Net;
using System.Net.Sockets;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Updates.Tests;

public sealed class UpdateCheckServiceTests : IDisposable
{
    private const string ReleaseJson = """{"tag":"v1.0","name":"First release","commit":"1111111111111111111111111111111111111111","pageUrl":"https://github.com/owner/suite/releases/tag/v1.0"}""";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly AppBuild _appBuild = new AppBuild();
    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);
    private readonly Lock _statesLock = new Lock();
    private readonly List<UpdateState> _publishedStates = [];
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly UpdateCheckService _service;

    public UpdateCheckServiceTests()
    {
        _eventBus.Subscribe<UpdateStatusChanged>(RecordState);
        _service = new UpdateCheckService(_appBuild, _eventBus, new FakeHttpClientFactory(_httpClient));
    }

    public void Dispose()
    {
        _service.Dispose();
        _httpClient.Dispose();
    }

    [Fact]
    public async Task ANewerReleaseIsANewerVersionAndAsksWithThisBuildsCommit()
    {
        (UpdateStatus status, string requestLine) = await CheckWithAnswerAsync($$"""{"lookup":"Found","release":{{ReleaseJson}},"apiBuild":"Outdated","askedBuild":"Outdated"}""");

        Assert.Equal(UpdateState.NewerVersion, status.State);
        Assert.Equal("First release", status.Release?.Name);
        Assert.True(status.IsModServerOutdated);
        Assert.Contains($"/latest-version?commit={_appBuild.Commit}", requestLine);
        Assert.Equal([UpdateState.Checking, UpdateState.NewerVersion], GetPublishedStates());
    }

    // An app offers to update only when the mod server has its file to hand out; otherwise it links to the release page.
    [Fact]
    public async Task TellsWhichFilesTheModServerOffers()
    {
        string files = """{"android-arm64-and-x64":{"state":"NotDownloaded","size":10,"sha256":"aa"}}""";
        (UpdateStatus status, _) = await CheckWithAnswerAsync($$"""{"lookup":"Found","release":{{ReleaseJson}},"apiBuild":"Outdated","askedBuild":"Outdated","files":{{files}}}""");

        Assert.Equal(["android-arm64-and-x64"], status.OfferedFileKinds);
    }

    [Fact]
    public async Task AReleaseWithoutFilesOffersNone()
    {
        (UpdateStatus status, _) = await CheckWithAnswerAsync($$"""{"lookup":"Found","release":{{ReleaseJson}},"apiBuild":"Outdated","askedBuild":"Outdated"}""");

        Assert.Empty(status.OfferedFileKinds);
    }

    [Theory]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"UpToDate"}""", UpdateState.UpToDate)]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"Unknown","askedBuild":"Unknown"}""", UpdateState.NotComparable)]
    [InlineData("""{"lookup":"NoRelease","apiBuild":"Unknown","askedBuild":"Unknown"}""", UpdateState.NoRelease)]
    [InlineData("""{"lookup":"Unreachable","apiBuild":"Unknown","askedBuild":"Unknown"}""", UpdateState.CouldNotCheck)]
    [InlineData("""not json""", UpdateState.CouldNotCheck)]
    public async Task TellsWhatTheModServerAnswered(string answer, UpdateState expectedState)
    {
        (UpdateStatus status, _) = await CheckWithAnswerAsync(answer.Replace("RELEASE", ReleaseJson));

        Assert.Equal(expectedState, status.State);
    }

    [Theory]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"Outdated","askedBuild":"Outdated","tooNewResources":["ships.json"]}""", UpdateState.NewerVersion)]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"UpToDate","tooNewResources":["ships.json"]}""", UpdateState.UpToDate)]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"Unknown","askedBuild":"Unknown","tooNewResources":["ships.json"]}""", UpdateState.NotComparable)]
    [InlineData("""{"lookup":"NoRelease","apiBuild":"Unknown","askedBuild":"Unknown","tooNewResources":["ships.json"]}""", UpdateState.NoRelease)]
    [InlineData("""{"lookup":"Unreachable","apiBuild":"Unknown","askedBuild":"Unknown","tooNewResources":["ships.json"]}""", UpdateState.CouldNotCheck)]
    public async Task TellsWhenTheModServerCannotReadTheShipList(string answer, UpdateState expectedState)
    {
        (UpdateStatus status, _) = await CheckWithAnswerAsync(answer.Replace("RELEASE", ReleaseJson));

        Assert.Equal(expectedState, status.State);
        Assert.True(status.IsShipOrCharacterListTooNew);
    }

    // The characters that are not ships are listed apart, but are part of what the apps call the ship list.
    [Fact]
    public async Task TellsWhenTheModServerCannotReadTheCharacterList()
    {
        string answer = """{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"UpToDate","tooNewResources":["characters.json"]}""";

        (UpdateStatus status, _) = await CheckWithAnswerAsync(answer.Replace("RELEASE", ReleaseJson));

        Assert.True(status.IsShipOrCharacterListTooNew);
    }

    [Theory]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"Outdated"}""")]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"Outdated","tooNewResources":[]}""")]
    [InlineData("""{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"Outdated","tooNewResources":["other.json"]}""")]
    [InlineData("""not json""")]
    public async Task TheShipListIsOnlyTooNewWhenTheModServerSaysSo(string answer)
    {
        (UpdateStatus status, _) = await CheckWithAnswerAsync(answer.Replace("RELEASE", ReleaseJson));

        Assert.False(status.IsShipOrCharacterListTooNew);
    }

    [Fact]
    public async Task AModServerThatDoesNotAnswerCouldNotBeAsked()
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        await _service.CheckAsync(new DiscoveredApi(AppIdentity.Name, new Uri($"http://127.0.0.1:{port}/")));

        Assert.Equal(UpdateState.CouldNotCheck, _service.Status.State);
    }

    [Fact]
    public async Task ChecksWhenTheModServerIsFound()
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        TaskCompletionSource<UpdateStatus> checkedStatus = new TaskCompletionSource<UpdateStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = _eventBus.Subscribe<UpdateStatusChanged>(change => SetWhenChecked(change.Status));
        Task<string> answering = AnswerOnceAsync(listener, """{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"UpToDate"}""".Replace("RELEASE", ReleaseJson));

        _eventBus.Publish(new ApiDiscoveryStateChanged(ApiDiscoveryState.Found, new DiscoveredApi(AppIdentity.Name, new Uri($"http://127.0.0.1:{port}/"))));
        await answering;
        UpdateStatus status = await checkedStatus.Task.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);

        Assert.Equal(UpdateState.UpToDate, status.State);

        void SetWhenChecked(UpdateStatus changed)
        {
            if (changed.State != UpdateState.Checking)
                checkedStatus.TrySetResult(changed);
        }
    }

    // The update route stays the same in every version, so a mod server the app does not use can still say there is a newer release.
    [Fact]
    public async Task ChecksAModServerOfAnotherVersion()
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        TaskCompletionSource<UpdateStatus> checkedStatus = new TaskCompletionSource<UpdateStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = _eventBus.Subscribe<UpdateStatusChanged>(change => SetWhenChecked(change.Status));
        Task<string> answering = AnswerOnceAsync(listener, """{"lookup":"Found","release":RELEASE,"apiBuild":"UpToDate","askedBuild":"Outdated"}""".Replace("RELEASE", ReleaseJson));

        _eventBus.Publish(new ApiDiscoveryStateChanged(ApiDiscoveryState.OtherVersion, new DiscoveredApi(AppIdentity.Name, new Uri($"http://127.0.0.1:{port}/"))));
        await answering;
        UpdateStatus status = await checkedStatus.Task.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);

        Assert.Equal(UpdateState.NewerVersion, status.State);

        void SetWhenChecked(UpdateStatus changed)
        {
            if (changed.State != UpdateState.Checking)
                checkedStatus.TrySetResult(changed);
        }
    }

    private async Task<(UpdateStatus Status, string RequestLine)> CheckWithAnswerAsync(string body)
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Task<string> answering = AnswerOnceAsync(listener, body);

        await _service.CheckAsync(new DiscoveredApi(AppIdentity.Name, new Uri($"http://127.0.0.1:{port}/")));
        string requestLine = await answering;

        return (_service.Status, requestLine);
    }

    // Takes one connection, reads the request up to the empty line that ends it, and answers with the body as JSON.
    // Returns the request's first line.
    private static async Task<string> AnswerOnceAsync(TcpListener listener, string body)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
        NetworkStream stream = client.GetStream();
        using StreamReader requestReader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        string requestLine = await requestReader.ReadLineAsync(TestContext.Current.CancellationToken) ?? string.Empty;
        while (!string.IsNullOrEmpty(await requestReader.ReadLineAsync(TestContext.Current.CancellationToken)))
        {
        }

        string response = $"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";
        await stream.WriteAsync(Encoding.UTF8.GetBytes(response), TestContext.Current.CancellationToken);

        return requestLine;
    }

    private void RecordState(UpdateStatusChanged change)
    {
        lock (_statesLock)
            _publishedStates.Add(change.Status.State);
    }

    private List<UpdateState> GetPublishedStates()
    {
        lock (_statesLock)
            return _publishedStates.ToList();
    }
}
