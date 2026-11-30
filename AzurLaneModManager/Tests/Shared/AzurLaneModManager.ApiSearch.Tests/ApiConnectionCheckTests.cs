using System.Net;
using System.Net.Sockets;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ApiSearch.Tests;

public sealed class ApiConnectionCheckTests : IDisposable
{
    private const string CheckingEvent = "checking";
    private const string LostEvent = "lost";
    private const string CheckedEvent = "checked";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan SlowAnswerDelay = TimeSpan.FromMilliseconds(500);

    private readonly Lock _eventsLock = new Lock();
    private readonly List<ApiConnectionLost> _publishedLosses = [];
    private readonly List<string> _publishedEvents = [];
    private readonly EventBus _eventBus;
    private readonly ApiSearchState _searchState;
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly ApiIdentityChecker _identityChecker;
    private readonly ApiConnectionCheck _check;
    private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
    private readonly Uri _baseUri;

    public ApiConnectionCheckTests()
    {
        _eventBus = new EventBus(null, exception => throw exception);
        _eventBus.Subscribe<ApiConnectionLost>(RecordLoss);
        _eventBus.Subscribe<ApiConnectionCheckChanged>(RecordCheckChange);

        _searchState = new ApiSearchState(_eventBus);
        _identityChecker = new ApiIdentityChecker(new FakeHttpClientFactory(_httpClient));
        _check = new ApiConnectionCheck(_searchState, _identityChecker, _eventBus);

        _listener.Start();
        _baseUri = new Uri($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");
    }

    public void Dispose()
    {
        _listener.Dispose();
        _httpClient.Dispose();
    }

    [Fact]
    public async Task AnApiThatAnswersIsKept()
    {
        FindApi();
        Task answering = AnswerOnceAsync("200 OK", AppIdentity.Name);

        await _check.CheckAsync(Timeout);
        await answering;

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Empty(GetPublishedLosses());
    }

    [Fact]
    public async Task AnApiThatNoLongerListensIsLostAndSaysSo()
    {
        FindApi();
        _listener.Stop();

        await _check.CheckAsync(Timeout);

        Assert.Equal(ApiDiscoveryState.NotFound, _searchState.State);
        ApiConnectionLost loss = Assert.Single(GetPublishedLosses());
        Assert.Equal(_baseUri, loss.Api.BaseUri);
    }

    [Fact]
    public async Task AnotherProgramOnTheAddressLosesTheApi()
    {
        FindApi();
        Task answering = AnswerOnceAsync("404 Not Found", "");

        await _check.CheckAsync(Timeout);
        await answering;

        Assert.Equal(ApiDiscoveryState.NotFound, _searchState.State);
        Assert.Single(GetPublishedLosses());
    }

    [Fact]
    public async Task NothingIsCheckedWhileNoApiIsFound()
    {
        int searchId = _searchState.BeginSearch();
        _listener.Stop();

        await _check.CheckAsync(Timeout);

        Assert.Equal(ApiDiscoveryState.Searching, _searchState.State);
        Assert.True(_searchState.IsCurrent(searchId));
        Assert.Empty(GetPublishedLosses());
    }

    [Fact]
    public async Task AnAnswerWithinTheQuietPeriodSaysNothingAboutChecking()
    {
        ApiConnectionCheck check = new ApiConnectionCheck(_searchState, _identityChecker, _eventBus, quietPeriod: TimeSpan.FromSeconds(5));
        FindApi();
        Task answering = AnswerOnceAsync("200 OK", AppIdentity.Name);

        await check.CheckAsync(Timeout);
        await answering;

        Assert.Empty(GetPublishedEvents());
    }

    [Fact]
    public async Task AnAnswerAfterTheQuietPeriodSaysTheCheckStartedAndEnded()
    {
        ApiConnectionCheck check = new ApiConnectionCheck(_searchState, _identityChecker, _eventBus, quietPeriod: TimeSpan.FromMilliseconds(100));
        FindApi();
        Task answering = AnswerOnceAsync("200 OK", AppIdentity.Name, SlowAnswerDelay);

        await check.CheckAsync(Timeout);
        await answering;

        Assert.Equal([CheckingEvent, CheckedEvent], GetPublishedEvents());
        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
    }

    [Fact]
    public async Task ALossAfterTheQuietPeriodIsSaidBeforeTheCheckEnds()
    {
        ApiConnectionCheck check = new ApiConnectionCheck(_searchState, _identityChecker, _eventBus, quietPeriod: TimeSpan.FromMilliseconds(100));
        FindApi();
        Task closing = CloseWithoutAnswerAsync(SlowAnswerDelay);

        await check.CheckAsync(Timeout);
        await closing;

        Assert.Equal([CheckingEvent, LostEvent, CheckedEvent], GetPublishedEvents());
        Assert.Equal(ApiDiscoveryState.NotFound, _searchState.State);
    }

    private void FindApi()
    {
        int searchId = _searchState.BeginSearch();
        _searchState.TryReportFound(searchId, new DiscoveredApi(AppIdentity.Name, _baseUri));
    }

    // Takes one connection, reads the request up to the empty line that ends it, and gives the answer, after a delay when one is given.
    private async Task AnswerOnceAsync(string status, string body, TimeSpan delay = default)
    {
        using TcpClient client = await _listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
        NetworkStream stream = client.GetStream();
        using StreamReader requestReader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        while (!string.IsNullOrEmpty(await requestReader.ReadLineAsync(TestContext.Current.CancellationToken)))
        {
        }

        await Task.Delay(delay, TestContext.Current.CancellationToken);

        string response = $"HTTP/1.1 {status}\r\nContent-Type: text/plain\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";
        await stream.WriteAsync(Encoding.UTF8.GetBytes(response), TestContext.Current.CancellationToken);
    }

    // Takes one connection and closes it after the delay without answering, as a mod server that stops does.
    private async Task CloseWithoutAnswerAsync(TimeSpan delay)
    {
        using TcpClient client = await _listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
        await Task.Delay(delay, TestContext.Current.CancellationToken);
    }

    private void RecordLoss(ApiConnectionLost loss)
    {
        lock (_eventsLock)
        {
            _publishedLosses.Add(loss);
            _publishedEvents.Add(LostEvent);
        }
    }

    private void RecordCheckChange(ApiConnectionCheckChanged change)
    {
        lock (_eventsLock)
            _publishedEvents.Add(change.IsChecking ? CheckingEvent : CheckedEvent);
    }

    private List<string> GetPublishedEvents()
    {
        lock (_eventsLock)
            return _publishedEvents.ToList();
    }

    private List<ApiConnectionLost> GetPublishedLosses()
    {
        lock (_eventsLock)
            return _publishedLosses.ToList();
    }
}
