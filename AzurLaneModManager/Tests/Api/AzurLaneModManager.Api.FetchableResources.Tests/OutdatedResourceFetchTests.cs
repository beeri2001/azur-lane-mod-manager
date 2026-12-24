using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace AzurLaneModManager.Api.FetchableResources.Tests;

/// <summary>
/// <see cref="FetchableResourceFetchService.FetchOutdatedAsync"/>: which resources it fetches again, and which it leaves.
/// </summary>
public sealed class OutdatedResourceFetchTests
{
    private static readonly Uri BaseAddress = new Uri("https://example.test/fetchable-resources/");
    private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 12, 24, 14, 2, 0, TimeSpan.Zero);
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly FakeResourceServer _server = new FakeResourceServer();
    private readonly FakeTimeProvider _timeProvider = new FakeTimeProvider(Now);

    [Fact]
    public async Task FetchesAResourceThatWasNeverFetched()
    {
        Serve("ships.json", "ships 1");
        FakeResource ships = new FakeResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);

        await service.FetchOutdatedAsync(TestContext.Current.CancellationToken);

        Assert.Equal("ships 1", ships.HeldContent);
    }

    [Fact]
    public async Task LeavesAResourceThatWasFetchedAMomentAgo()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Serve("ships.json", "ships 1");
        FakeResource ships = new FakeResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);
        await service.FetchAllAsync(cancellationToken);
        Serve("ships.json", "ships 2");
        _timeProvider.Advance(FetchableResourceFetchService.RecentFetchAge - TimeSpan.FromSeconds(1));

        await service.FetchOutdatedAsync(cancellationToken);

        Assert.Equal("ships 1", ships.HeldContent);
        Assert.Equal(Now, service.GetLastFetch("ships.json")?.FetchedAt);
    }

    [Fact]
    public async Task FetchesAResourceAgainOnceItsLastFetchIsNoLongerRecent()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Serve("ships.json", "ships 1");
        FakeResource ships = new FakeResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);
        await service.FetchAllAsync(cancellationToken);
        Serve("ships.json", "ships 2");
        _timeProvider.Advance(FetchableResourceFetchService.RecentFetchAge);

        await service.FetchOutdatedAsync(cancellationToken);

        Assert.Equal("ships 2", ships.HeldContent);
    }

    // A copy that could not be taken in says nothing about the newest one, so it is tried again however recent it was.
    [Theory]
    [InlineData(null)]
    [InlineData(FakeResource.InvalidContent)]
    [InlineData(FakeResource.TooNewContent)]
    [InlineData(FakeResource.FailingContent)]
    public async Task FetchesAResourceAgainWhoseLastFetchWasNotTakenIn(string? firstContent)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        if (firstContent is not null)
            Serve("ships.json", firstContent);
        FakeResource ships = new FakeResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);
        await service.FetchAllAsync(cancellationToken);
        Serve("ships.json", "ships 1");

        await service.FetchOutdatedAsync(cancellationToken);

        Assert.Equal("ships 1", ships.HeldContent);
    }

    [Fact]
    public async Task FetchesOnlyTheResourcesThatNeedIt()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Serve("ships.json", "ships 1");
        FakeResource ships = new FakeResource("ships.json");
        FakeResource characters = new FakeResource("characters.json");
        using FetchableResourceFetchService service = CreateService(ships, characters);
        await service.FetchAllAsync(cancellationToken);
        Serve("characters.json", "characters 1");

        await service.FetchOutdatedAsync(cancellationToken);

        Assert.Equal(1, ships.ApplyCount);
        Assert.Equal("characters 1", characters.HeldContent);
    }

    // A clock that was set back, such as a Raspberry Pi's once it reads the time from the network, must not make an old fetch look recent for hours.
    [Fact]
    public async Task FetchesAResourceAgainWhoseLastFetchLiesInTheFuture()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Serve("ships.json", "ships 1");
        FakeResource ships = new FakeResource("ships.json");
        SettableClock clock = new SettableClock(Now);
        using FetchableResourceFetchService service = CreateService(clock, ships);
        await service.FetchAllAsync(cancellationToken);
        Serve("ships.json", "ships 2");
        clock.UtcNow = Now - TimeSpan.FromHours(3);

        await service.FetchOutdatedAsync(cancellationToken);

        Assert.Equal("ships 2", ships.HeldContent);
    }

    // Two imports that start together, or one just after the mod server started: the second finds what the first fetched.
    [Fact]
    public async Task FetchesOnceForTwoThatAskTogether()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Serve("ships.json", "ships 1");
        BlockingResource ships = new BlockingResource("ships.json");
        using FetchableResourceFetchService service = CreateService(ships);
        Task first = service.FetchOutdatedAsync(cancellationToken);
        await ships.FirstEntered.WaitAsync(WaitTimeout, cancellationToken);

        Task second = service.FetchOutdatedAsync(cancellationToken);
        Assert.False(second.IsCompleted);
        ships.Release();
        await Task.WhenAll(first, second).WaitAsync(WaitTimeout, cancellationToken);

        Assert.Equal(1, ships.ApplyCount);
    }

    private void Serve(string fileName, string content) =>
        _server.Serve(new Uri(BaseAddress, fileName), content);

    private FetchableResourceFetchService CreateService(params IFetchableResource[] resources) =>
        CreateService(_timeProvider, resources);

    private FetchableResourceFetchService CreateService(TimeProvider timeProvider, params IFetchableResource[] resources)
    {
        FetchableResourceSettings settings = new FetchableResourceSettings(BaseAddress, TimeSpan.FromHours(6));
        GitHubFetchableResourceClient client = new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(_server)), settings);

        return new FetchableResourceFetchService(resources, client, new TooNewResourceService(), timeProvider, NullLogger<FetchableResourceFetchService>.Instance);
    }

    // The testing package's clock refuses to go back.
    private sealed class SettableClock : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; }

        public SettableClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() =>
            UtcNow;
    }
}
