using Microsoft.Extensions.Logging.Abstractions;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.FetchableResources.Tests;

public sealed class FetchableResourceRefresherTests
{
    private static readonly Uri BaseAddress = new Uri("https://example.test/fetchable-resources/");
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task FetchesEveryResourceWhenItStarts()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FakeResourceServer server = new FakeResourceServer();
        server.Serve(new Uri(BaseAddress, "ships.json"), "ships 1");
        server.Serve(new Uri(BaseAddress, "other.json"), "other 1");
        FakeResource ships = new FakeResource("ships.json");
        FakeResource other = new FakeResource("other.json");
        FetchableResourceSettings settings = new FetchableResourceSettings(BaseAddress, TimeSpan.FromHours(6));
        GitHubFetchableResourceClient client = new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(server)), settings);
        using FetchableResourceFetchService fetchService = new FetchableResourceFetchService([ships, other], client, new TooNewResourceService(), TimeProvider.System, NullLogger<FetchableResourceFetchService>.Instance);
        using FetchableResourceRefresher refresher = new FetchableResourceRefresher(fetchService, settings, TimeProvider.System);

        await refresher.StartAsync(cancellationToken);
        string[] contents = await Task.WhenAll(ships.FirstContent, other.FirstContent).WaitAsync(WaitTimeout, cancellationToken);
        await refresher.StopAsync(cancellationToken);

        Assert.Equal(new[] { "ships 1", "other 1" }, contents);
    }

    // One resource failing does not keep the others from being fetched.
    [Fact]
    public async Task FetchesTheOtherResourcesWhenOneFails()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FakeResourceServer server = new FakeResourceServer();
        server.Serve(new Uri(BaseAddress, "broken.json"), FakeResource.InvalidContent);
        server.Serve(new Uri(BaseAddress, "ships.json"), "ships 1");
        FakeResource broken = new FakeResource("broken.json");
        FakeResource ships = new FakeResource("ships.json");
        FetchableResourceSettings settings = new FetchableResourceSettings(BaseAddress, TimeSpan.FromHours(6));
        GitHubFetchableResourceClient client = new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(server)), settings);
        using FetchableResourceFetchService fetchService = new FetchableResourceFetchService([broken, ships], client, new TooNewResourceService(), TimeProvider.System, NullLogger<FetchableResourceFetchService>.Instance);
        using FetchableResourceRefresher refresher = new FetchableResourceRefresher(fetchService, settings, TimeProvider.System);

        await refresher.StartAsync(cancellationToken);
        string content = await ships.FirstContent.WaitAsync(WaitTimeout, cancellationToken);
        await refresher.StopAsync(cancellationToken);

        Assert.Equal("ships 1", content);
        Assert.Null(broken.HeldContent);
    }

    [Fact]
    public async Task RecordsWhichResourcesWereTooNew()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FakeResourceServer server = new FakeResourceServer();
        server.Serve(new Uri(BaseAddress, "ships.json"), FakeResource.TooNewContent);
        server.Serve(new Uri(BaseAddress, "other.json"), "other 1");
        server.Serve(new Uri(BaseAddress, "broken.json"), FakeResource.InvalidContent);
        FakeResource ships = new FakeResource("ships.json");
        FakeResource other = new FakeResource("other.json");
        FakeResource broken = new FakeResource("broken.json");
        FetchableResourceSettings settings = new FetchableResourceSettings(BaseAddress, TimeSpan.FromHours(6));
        GitHubFetchableResourceClient client = new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(server)), settings);
        TooNewResourceService tooNewResources = new TooNewResourceService();
        using FetchableResourceFetchService fetchService = new FetchableResourceFetchService([ships, other, broken], client, tooNewResources, TimeProvider.System, NullLogger<FetchableResourceFetchService>.Instance);
        using FetchableResourceRefresher refresher = new FetchableResourceRefresher(fetchService, settings, TimeProvider.System);

        await refresher.StartAsync(cancellationToken);
        await Task.WhenAll(ships.FirstContent, other.FirstContent, broken.FirstContent).WaitAsync(WaitTimeout, cancellationToken);
        // Stopping waits for the round of fetches to finish.
        await refresher.StopAsync(cancellationToken);

        Assert.Equal(new[] { "ships.json" }, tooNewResources.FileNames);
    }
}
