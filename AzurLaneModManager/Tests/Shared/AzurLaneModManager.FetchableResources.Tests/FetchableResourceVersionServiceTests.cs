using System.Net;
using System.Net.Sockets;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources.Tests.Support;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.FetchableResources.Tests;

public sealed class FetchableResourceVersionServiceTests : IDisposable
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);
    private readonly FakeApiDiscovery _discovery = new FakeApiDiscovery();
    private readonly FakeModServer _server = new FakeModServer();
    private readonly Lock _changesLock = new Lock();
    private readonly List<FetchableResourceChanged> _changes = [];
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly FetchableResourceVersionService _service;

    public FetchableResourceVersionServiceTests()
    {
        _eventBus.Subscribe<FetchableResourceChanged>(RecordChange);
        _service = new FetchableResourceVersionService(_discovery, _eventBus, new FakeHttpClientFactory(_httpClient));
    }

    public void Dispose()
    {
        _service.Dispose();
        _httpClient.Dispose();
        _server.Dispose();
    }

    [Fact]
    public async Task TheFirstCheckTellsEveryResourceTheModServerHoldsAndAsksTheVersionsRoute()
    {
        Find(_server.Api);

        string requestLine = await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "1"), ("other.json", "7")));

        Assert.Contains(GetFetchableResourceVersionsRequest.Route, requestLine);
        Assert.Equal([("other.json", "7"), ("ships.json", "1")], GetChanges().Select(change => (change.FileName, change.Version)).Order());
        Assert.All(GetChanges(), change => Assert.Same(_server.Api, change.Api));
    }

    [Fact]
    public async Task AResourceTheModServerHasNotFetchedYetIsNotTold()
    {
        Find(_server.Api);

        await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "")));

        Assert.Empty(GetChanges());
    }

    [Fact]
    public async Task TellsOnlyAResourceWhoseVersionChanged()
    {
        Find(_server.Api);
        await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "1"), ("other.json", "7")));

        await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "1"), ("other.json", "7")));
        int changesWhenTheSame = GetChanges().Count;
        await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "2"), ("other.json", "7")));

        Assert.Equal(2, changesWhenTheSame);
        FetchableResourceChanged change = GetChanges()[^1];
        Assert.Equal(3, GetChanges().Count);
        Assert.Equal(("ships.json", "2"), (change.FileName, change.Version));
    }

    [Fact]
    public async Task TellsEveryResourceAgainForAnotherModServer()
    {
        using FakeModServer otherServer = new FakeModServer();
        Find(_server.Api);
        await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "1")));

        Find(otherServer.Api);
        Task<string> answering = otherServer.AnswerOnceAsync(FakeModServer.VersionsAnswer(("ships.json", "1")));
        await _service.CheckAsync();
        await answering;

        Assert.Equal(2, GetChanges().Count);
        Assert.Same(otherServer.Api, GetChanges()[^1].Api);
    }

    [Fact]
    public async Task AModServerThatDoesNotAnswerTellsNothingAndKeepsWhatWasSeen()
    {
        Find(_server.Api);
        await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "1")));
        DiscoveredApi unreachable = CreateUnreachableApi();

        Find(unreachable);
        await _service.CheckAsync();
        Find(_server.Api);
        await CheckWithAnswerAsync(FakeModServer.VersionsAnswer(("ships.json", "1")));

        Assert.Single(GetChanges());
    }

    [Fact]
    public async Task ChecksNothingWhileNoModServerIsFound()
    {
        await _service.CheckAsync();

        Assert.Empty(GetChanges());
    }

    [Fact]
    public async Task ChecksWhenTheModServerIsFound()
    {
        TaskCompletionSource<FetchableResourceChanged> told = new TaskCompletionSource<FetchableResourceChanged>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = _eventBus.Subscribe<FetchableResourceChanged>(change => told.TrySetResult(change));
        Task<string> answering = _server.AnswerOnceAsync(FakeModServer.VersionsAnswer(("ships.json", "1")));

        Find(_server.Api);
        _eventBus.Publish(new ApiDiscoveryStateChanged(ApiDiscoveryState.Found, _server.Api));
        await answering;
        FetchableResourceChanged change = await told.Task.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);

        Assert.Equal(("ships.json", "1"), (change.FileName, change.Version));
    }

    [Fact]
    public async Task ACheckEndsOnlyOnceTheResourcesAreReadAgain()
    {
        TaskCompletionSource handlerStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource handlerGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = _eventBus.Subscribe<FetchableResourceChanged>(ReadAgainAsync);
        Find(_server.Api);
        Task<string> answering = _server.AnswerOnceAsync(FakeModServer.VersionsAnswer(("ships.json", "1")));

        Task checking = _service.CheckAsync();
        await handlerStarted.Task.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        bool wasDoneWhileReading = checking.IsCompleted;
        handlerGate.SetResult();
        await checking.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        await answering;

        Assert.False(wasDoneWhileReading);

        async Task ReadAgainAsync(FetchableResourceChanged change)
        {
            handlerStarted.SetResult();
            await handlerGate.Task;
        }
    }

    private void Find(DiscoveredApi api)
    {
        _discovery.State = ApiDiscoveryState.Found;
        _discovery.Api = api;
    }

    private async Task<string> CheckWithAnswerAsync(string body)
    {
        Task<string> answering = _server.AnswerOnceAsync(body);
        await _service.CheckAsync();

        return await answering;
    }

    // An address on a port nothing listens on.
    private static DiscoveredApi CreateUnreachableApi()
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return new DiscoveredApi(AppIdentity.Name, new Uri($"http://127.0.0.1:{port}/"));
    }

    private void RecordChange(FetchableResourceChanged change)
    {
        lock (_changesLock)
            _changes.Add(change);
    }

    private List<FetchableResourceChanged> GetChanges()
    {
        lock (_changesLock)
            return _changes.ToList();
    }
}
