using System.Net;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Tests;

public sealed class ApiConnectionLossHandlerTests
{
    private const string BaseUri = "http://127.0.0.1:36363/";
    private const string ModsUri = BaseUri + "mods";

    private readonly Lock _lossesLock = new Lock();
    private readonly List<ApiConnectionLost> _publishedLosses = [];
    private readonly EventBus _eventBus;
    private readonly ApiSearchState _searchState;

    public ApiConnectionLossHandlerTests()
    {
        _eventBus = new EventBus(null, exception => throw exception);
        _eventBus.Subscribe<ApiConnectionLost>(RecordLoss);

        _searchState = new ApiSearchState(_eventBus);
        int searchId = _searchState.BeginSearch();
        _searchState.TryReportFound(searchId, new DiscoveredApi(AppIdentity.Name, new Uri(BaseUri)));
    }

    [Theory]
    [InlineData(HttpRequestError.ConnectionError)]
    [InlineData(HttpRequestError.NameResolutionError)]
    public async Task ARequestThatCannotConnectLosesTheApiAndSaysSo(HttpRequestError error)
    {
        HttpRequestException failure = new HttpRequestException(error);
        using HttpClient client = CreateClient(_ => throw failure);

        HttpRequestException thrown = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(ModsUri, TestContext.Current.CancellationToken));

        Assert.Same(failure, thrown);
        Assert.Equal(ApiDiscoveryState.NotFound, _searchState.State);
        ApiConnectionLost loss = Assert.Single(GetPublishedLosses());
        Assert.Equal(new Uri(BaseUri), loss.Api.BaseUri);
    }

    [Fact]
    public async Task AnErrorAnswerLosesNothing()
    {
        using HttpClient client = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        using HttpResponseMessage response = await client.GetAsync(ModsUri, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Empty(GetPublishedLosses());
    }

    [Fact]
    public async Task AFailureAfterConnectingLosesNothing()
    {
        using HttpClient client = CreateClient(_ => throw new HttpRequestException(HttpRequestError.ResponseEnded));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(ModsUri, TestContext.Current.CancellationToken));

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Empty(GetPublishedLosses());
    }

    [Fact]
    public async Task ACancelledRequestLosesNothing()
    {
        using HttpClient client = CreateClient(_ => throw new TaskCanceledException());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAsync(ModsUri, TestContext.Current.CancellationToken));

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Empty(GetPublishedLosses());
    }

    [Fact]
    public async Task SeveralRequestsThatCannotConnectSayItOnce()
    {
        using HttpClient client = CreateClient(_ => throw new HttpRequestException(HttpRequestError.ConnectionError));

        Task[] requests = [.. Enumerable.Range(0, 5).Select(_ => SendIgnoringFailureAsync(client))];
        await Task.WhenAll(requests);

        Assert.Single(GetPublishedLosses());
    }

    private HttpClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> answer) =>
        new HttpClient(new ApiConnectionLossHandler(_searchState, _eventBus) { InnerHandler = new StubHandler(answer) });

    private static async Task SendIgnoringFailureAsync(HttpClient client)
    {
        try
        {
            using HttpResponseMessage response = await client.GetAsync(ModsUri, TestContext.Current.CancellationToken);
        }
        catch (HttpRequestException)
        {
        }
    }

    private void RecordLoss(ApiConnectionLost loss)
    {
        lock (_lossesLock)
            _publishedLosses.Add(loss);
    }

    private List<ApiConnectionLost> GetPublishedLosses()
    {
        lock (_lossesLock)
            return _publishedLosses.ToList();
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _answer;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer)
        {
            _answer = answer;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.Run(() => _answer(request), cancellationToken);
    }
}
