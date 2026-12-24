using System.Net;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.FetchableResources;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class OutdatedResourceRefresherTests : IDisposable
{
    private const string VersionsAnswer = """{"versions":{"ships.json":"2"}}""";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);
    private readonly FakeTimeProvider _timeProvider = new FakeTimeProvider();
    private readonly FakeDiscovery _discovery = new FakeDiscovery();
    private readonly FakeModServer _modServer = new FakeModServer();
    private readonly HttpClient _httpClient;
    private readonly FetchableResourceVersionService _versionService;
    private readonly OutdatedResourceRefresher _refresher;
    private readonly Lock _eventsLock = new Lock();
    private readonly List<string> _changedFileNames = [];
    private readonly List<ProgressChanged> _progressChanges = [];
    private readonly TaskCompletionSource _progressStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public OutdatedResourceRefresherTests()
    {
        _eventBus.Subscribe<FetchableResourceChanged>(RecordChange);
        _eventBus.Subscribe<ProgressChanged>(RecordProgress);
        _httpClient = new HttpClient(_modServer);
        FakeHttpClientFactory httpClientFactory = new FakeHttpClientFactory(_httpClient);
        _versionService = new FetchableResourceVersionService(_discovery, _eventBus, httpClientFactory);
        _refresher = new OutdatedResourceRefresher(_discovery, new FetchableResourceClient(new ApiRequestSender(httpClientFactory)), _versionService, new ProgressService(_eventBus), _timeProvider);
    }

    public void Dispose()
    {
        _versionService.Dispose();
        _httpClient.Dispose();
    }

    [Fact]
    public async Task HasTheModServerFetchFirstThenTellsWhatChanged()
    {
        await _refresher.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new[] { RefreshOutdatedFetchableResourcesRequest.Route, GetFetchableResourceVersionsRequest.Route }, _modServer.GetRequestedPaths());
        Assert.Equal(new[] { "ships.json" }, GetChangedFileNames());
    }

    [Fact]
    public async Task ShowsNoProgressWhenTheModServerAnswersAtOnce()
    {
        await _refresher.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Empty(GetProgressChanges());
    }

    [Fact]
    public async Task ShowsProgressWhileTheModServerIsBusy()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _modServer.HoldRefresh();
        Task refreshing = _refresher.RefreshAsync(cancellationToken);
        Assert.Empty(GetProgressChanges());

        _timeProvider.Advance(OutdatedResourceRefresher.ProgressDelay);
        await _progressStarted.Task.WaitAsync(WaitTimeout, cancellationToken);
        Assert.False(refreshing.IsCompleted);

        _modServer.ReleaseRefresh();
        await refreshing.WaitAsync(WaitTimeout, cancellationToken);
        IReadOnlyList<ProgressChanged> progressChanges = GetProgressChanges();
        Assert.Equal(FetchableResourceProgressKind.Refresh, progressChanges[0].Kind);
        Assert.True(progressChanges[^1].HasEnded);
        Assert.Equal(new[] { "ships.json" }, GetChangedFileNames());
    }

    [Fact]
    public async Task GoesOnWithWhatTheModServerHoldsWhenItTakesTooLong()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _modServer.HoldRefresh();
        Task refreshing = _refresher.RefreshAsync(cancellationToken);
        _timeProvider.Advance(OutdatedResourceRefresher.ProgressDelay);
        await _progressStarted.Task.WaitAsync(WaitTimeout, cancellationToken);

        _timeProvider.Advance(OutdatedResourceRefresher.MaximumWait);
        await refreshing.WaitAsync(WaitTimeout, cancellationToken);

        Assert.True(GetProgressChanges()[^1].HasEnded);
        Assert.Equal(new[] { "ships.json" }, GetChangedFileNames());
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "")]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task GoesOnWithWhatTheModServerHoldsWhenItFails(HttpStatusCode statusCode, string body)
    {
        _modServer.AnswerRefreshWith(statusCode, body);

        await _refresher.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new[] { "ships.json" }, GetChangedFileNames());
    }

    [Fact]
    public async Task GoesOnWhenTheModServerCannotBeReached()
    {
        _modServer.BeUnreachable();

        await _refresher.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Empty(GetChangedFileNames());
    }

    [Fact]
    public async Task StopsWhenItIsCancelled()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _modServer.HoldRefresh();
        Task refreshing = _refresher.RefreshAsync(cancellation.Token);
        _timeProvider.Advance(OutdatedResourceRefresher.ProgressDelay);
        await _progressStarted.Task.WaitAsync(WaitTimeout, cancellationToken);

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => refreshing.WaitAsync(WaitTimeout, cancellationToken));
        Assert.True(GetProgressChanges()[^1].HasEnded);
        Assert.Equal(new[] { RefreshOutdatedFetchableResourcesRequest.Route }, _modServer.GetRequestedPaths());
    }

    [Fact]
    public async Task AsksNothingWhileNoModServerIsFound()
    {
        _discovery.Api = null;

        await _refresher.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Empty(_modServer.GetRequestedPaths());
    }

    private void RecordChange(FetchableResourceChanged change)
    {
        lock (_eventsLock)
            _changedFileNames.Add(change.FileName);
    }

    private void RecordProgress(ProgressChanged progressChanged)
    {
        lock (_eventsLock)
            _progressChanges.Add(progressChanged);

        _progressStarted.TrySetResult();
    }

    private IReadOnlyList<string> GetChangedFileNames()
    {
        lock (_eventsLock)
            return _changedFileNames.ToList();
    }

    private IReadOnlyList<ProgressChanged> GetProgressChanges()
    {
        lock (_eventsLock)
            return _progressChanges.ToList();
    }

    /// <summary>
    /// Plays the app's search for the mod server, which found one unless the test says otherwise.
    /// </summary>
    private sealed class FakeDiscovery : IApiDiscovery
    {
        public ApiDiscoveryState State => Api is null ? ApiDiscoveryState.NotFound : ApiDiscoveryState.Found;

        public DiscoveredApi? Api { get; set; } = new DiscoveredApi(AppIdentity.Name, new Uri("http://mod-server.test/"));

        public DiscoveredApi? AnsweringApi => Api;

        public Task CheckConnectionAsync() =>
            Task.CompletedTask;
    }

    /// <summary>
    /// Answers both routes with the versions it holds, and lets the test hold back, change or fail the refresh.
    /// </summary>
    private sealed class FakeModServer : HttpMessageHandler
    {
        private readonly Lock _lock = new Lock();
        private readonly List<string> _requestedPaths = [];
        private TaskCompletionSource? _refreshGate;
        private HttpStatusCode _refreshStatusCode = HttpStatusCode.OK;
        private string _refreshBody = VersionsAnswer;
        private bool _isUnreachable;

        public void HoldRefresh() =>
            _refreshGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public void ReleaseRefresh() =>
            _refreshGate?.SetResult();

        public void AnswerRefreshWith(HttpStatusCode statusCode, string body)
        {
            _refreshStatusCode = statusCode;
            _refreshBody = body;
        }

        public void BeUnreachable() =>
            _isUnreachable = true;

        public IReadOnlyList<string> GetRequestedPaths()
        {
            lock (_lock)
                return _requestedPaths.ToList();
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.AbsolutePath;
            lock (_lock)
                _requestedPaths.Add(path);
            if (_isUnreachable)
                throw new HttpRequestException("The test's mod server cannot be reached.");
            if (path != RefreshOutdatedFetchableResourcesRequest.Route)
                return CreateAnswer(HttpStatusCode.OK, VersionsAnswer);

            if (_refreshGate is not null)
                await _refreshGate.Task.WaitAsync(cancellationToken);

            return CreateAnswer(_refreshStatusCode, _refreshBody);
        }

        private static HttpResponseMessage CreateAnswer(HttpStatusCode statusCode, string body) =>
            new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
