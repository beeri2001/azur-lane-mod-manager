using Microsoft.Extensions.Logging.Abstractions;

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
        FetchableResourceClient client = new FetchableResourceClient(new HttpClient(server), settings);
        using FetchableResourceRefresher refresher = new FetchableResourceRefresher([ships, other], client, settings, TimeProvider.System, NullLogger<FetchableResourceRefresher>.Instance);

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
        FetchableResourceClient client = new FetchableResourceClient(new HttpClient(server), settings);
        using FetchableResourceRefresher refresher = new FetchableResourceRefresher([broken, ships], client, settings, TimeProvider.System, NullLogger<FetchableResourceRefresher>.Instance);

        await refresher.StartAsync(cancellationToken);
        string content = await ships.FirstContent.WaitAsync(WaitTimeout, cancellationToken);
        await refresher.StopAsync(cancellationToken);

        Assert.Equal("ships 1", content);
        Assert.Null(broken.HeldContent);
    }
}
