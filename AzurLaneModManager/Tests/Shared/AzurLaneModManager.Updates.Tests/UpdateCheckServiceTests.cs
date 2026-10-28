using System.Net;
using System.Net.Sockets;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Updates.Tests;

public sealed class UpdateCheckServiceTests : IDisposable
{
    private const string ReleaseJson = """{"tag":"v1.0","name":"First release","commit":"1111111111111111111111111111111111111111","pageUrl":"https://github.com/owner/suite/releases/tag/v1.0"}""";
    private const string NewerVersionAnswer = $$"""{"lookup":"Found","release":{{ReleaseJson}},"apiBuild":"UpToDate","askedBuild":"Outdated"}""";
    private const string UpToDateAnswer = $$"""{"lookup":"Found","release":{{ReleaseJson}},"apiBuild":"UpToDate","askedBuild":"UpToDate"}""";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly AppBuild _appBuild = new AppBuild();
    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);
    private readonly Lock _statesLock = new Lock();
    private readonly List<UpdateState> _publishedStates = [];
    private readonly UpdateCheckService _service;

    public UpdateCheckServiceTests()
    {
        _eventBus.Subscribe<UpdateStatusChanged>(RecordState);
        _service = new UpdateCheckService(_appBuild, _settingsStore, _eventBus);
    }

    public void Dispose() =>
        _service.Dispose();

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

    [Fact]
    public async Task ASkippedReleaseIsASkippedVersion()
    {
        _settingsStore.Write(Setting.SkippedVersion, "v1.0");

        (UpdateStatus status, _) = await CheckWithAnswerAsync(NewerVersionAnswer);

        Assert.Equal(UpdateState.SkippedVersion, status.State);
        Assert.Equal("First release", status.Release?.Name);
    }

    [Fact]
    public async Task AReleaseNewerThanTheSkippedOneIsANewerVersionAgain()
    {
        _settingsStore.Write(Setting.SkippedVersion, "v0.9");

        (UpdateStatus status, _) = await CheckWithAnswerAsync(NewerVersionAnswer);

        Assert.Equal(UpdateState.NewerVersion, status.State);
    }

    [Fact]
    public async Task SkippingTheNewerVersionSavesItAndTellsTheApps()
    {
        await CheckWithAnswerAsync(NewerVersionAnswer);

        _service.SetVersionSkipped(true);

        Assert.Equal(UpdateState.SkippedVersion, _service.Status.State);
        Assert.Equal("First release", _service.Status.Release?.Name);
        Assert.Equal("v1.0", _settingsStore.Read(Setting.SkippedVersion));

        _service.SetVersionSkipped(false);

        Assert.Equal(UpdateState.NewerVersion, _service.Status.State);
        Assert.NotEqual("v1.0", _settingsStore.Read(Setting.SkippedVersion));
        Assert.Equal([UpdateState.Checking, UpdateState.NewerVersion, UpdateState.SkippedVersion, UpdateState.NewerVersion], GetPublishedStates());
    }

    [Fact]
    public async Task SkippingDoesNothingWithoutANewerVersion()
    {
        await CheckWithAnswerAsync(UpToDateAnswer);

        _service.SetVersionSkipped(true);

        Assert.Equal(UpdateState.UpToDate, _service.Status.State);
        Assert.Null(_settingsStore.Read(Setting.SkippedVersion));
        Assert.Equal([UpdateState.Checking, UpdateState.UpToDate], GetPublishedStates());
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
