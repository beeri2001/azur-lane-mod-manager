using Microsoft.Extensions.Logging.Abstractions;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.FetchableResources.Tests;

public sealed class FetchableResourceFetchServiceTests
{
    private static readonly Uri BaseAddress = new Uri("https://example.test/fetchable-resources/");
    private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 11, 16, 14, 2, 0, TimeSpan.Zero);
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly FakeResourceServer _server = new FakeResourceServer();
    private readonly TooNewResourceService _tooNewResources = new TooNewResourceService();

    [Fact]
    public void HasNoLastFetchBeforeTheFirstFetch()
    {
        FakeResource ships = new FakeResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);

        Assert.Null(service.GetLastFetch("ships.json"));
    }

    [Fact]
    public async Task RecordsTheOutcomeAndTimeOfEachResourcesFetch()
    {
        _server.Serve(new Uri(BaseAddress, "ships.json"), "ships 1");
        _server.Serve(new Uri(BaseAddress, "broken.json"), FakeResource.InvalidContent);
        _server.Serve(new Uri(BaseAddress, "new.json"), FakeResource.TooNewContent);
        FakeResource ships = new FakeResource("ships.json");
        FakeResource missing = new FakeResource("missing.json");
        FakeResource broken = new FakeResource("broken.json");
        FakeResource tooNew = new FakeResource("new.json");
        using FetchableResourceFetchService service = CreateService(ships, missing, broken, tooNew);

        await service.FetchAllAsync(TestContext.Current.CancellationToken);

        AssertLastFetch(service, "ships.json", FetchableResourceOutcome.Updated);
        AssertLastFetch(service, "missing.json", FetchableResourceOutcome.Unreachable);
        AssertLastFetch(service, "broken.json", FetchableResourceOutcome.NotValid);
        AssertLastFetch(service, "new.json", FetchableResourceOutcome.TooNew);
    }

    [Fact]
    public async Task KeepsOnlyTheLatestFetch()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(new Uri(BaseAddress, "ships.json"), "ships 1");
        FakeResource ships = new FakeResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);
        await service.FetchAllAsync(cancellationToken);

        await service.FetchAllAsync(cancellationToken);

        AssertLastFetch(service, "ships.json", FetchableResourceOutcome.AlreadyCurrent);
    }

    // A resource that fails in another way (such as an unusable database) is recorded as failed, and the others are still fetched.
    [Fact]
    public async Task RecordsAResourceThatFailedAndFetchesTheOthers()
    {
        _server.Serve(new Uri(BaseAddress, "failing.json"), FakeResource.FailingContent);
        _server.Serve(new Uri(BaseAddress, "ships.json"), "ships 1");
        FakeResource failing = new FakeResource("failing.json");
        FakeResource ships = new FakeResource("ships.json");
        using FetchableResourceFetchService service = CreateService(failing, ships);

        await service.FetchAllAsync(TestContext.Current.CancellationToken);

        AssertLastFetch(service, "failing.json", FetchableResourceOutcome.Failed);
        AssertLastFetch(service, "ships.json", FetchableResourceOutcome.Updated);
    }

    [Fact]
    public async Task RecordsWhichResourcesWereTooNew()
    {
        _server.Serve(new Uri(BaseAddress, "ships.json"), FakeResource.TooNewContent);
        _server.Serve(new Uri(BaseAddress, "other.json"), "other 1");
        FakeResource ships = new FakeResource("ships.json");
        FakeResource other = new FakeResource("other.json");
        using FetchableResourceFetchService service = CreateService(ships, other);

        await service.FetchAllAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new[] { "ships.json" }, _tooNewResources.FileNames);
    }

    // A fetch asked for while another runs waits for it, then fetches every resource again.
    [Fact]
    public async Task RunsOneFetchAtATime()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(new Uri(BaseAddress, "ships.json"), "ships 1");
        BlockingResource ships = new BlockingResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);
        Task first = service.FetchAllAsync(cancellationToken);
        await ships.FirstEntered.WaitAsync(WaitTimeout, cancellationToken);

        Task second = service.FetchAllAsync(cancellationToken);
        Assert.False(second.IsCompleted);
        ships.Release();
        await Task.WhenAll(first, second).WaitAsync(WaitTimeout, cancellationToken);

        Assert.Equal(2, ships.ApplyCount);
        Assert.Equal(1, ships.MostAtOnce);
    }

    private FetchableResourceFetchService CreateService(params IFetchableResource[] resources)
    {
        FetchableResourceSettings settings = new FetchableResourceSettings(BaseAddress, TimeSpan.FromHours(6));
        GitHubFetchableResourceClient client = new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(_server)), settings);

        return new FetchableResourceFetchService(resources, client, _tooNewResources, new FixedTimeProvider(Now), NullLogger<FetchableResourceFetchService>.Instance);
    }

    private static void AssertLastFetch(FetchableResourceFetchService service, string fileName, FetchableResourceOutcome outcome)
    {
        LastFetch? lastFetch = service.GetLastFetch(fileName);

        Assert.NotNull(lastFetch);
        Assert.Equal(outcome, lastFetch.Outcome);
        Assert.Equal(Now, lastFetch.FetchedAt);
    }
}
