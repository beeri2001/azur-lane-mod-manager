using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

// The test host's mod server cannot reach GitHub, so every fetch it runs is unreachable.
public sealed class FetchableResourceClientTests
{
    [Fact]
    public async Task GetsTheVersionsBeforeAnyFetch()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        FetchableResourceClient client = new FetchableResourceClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        FetchableResourceVersions versions = await client.GetVersionsAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal(string.Empty, versions.Versions[FetchableResourceNames.Ships]);
        Assert.Empty(versions.LastFetches);
    }

    [Fact]
    public async Task HasTheModServerFetchNowAndGetsHowEachFetchEnded()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        FetchableResourceClient client = new FetchableResourceClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        FetchableResourceVersions versions = await client.RefreshAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal(FetchableResourceFetchOutcome.Unreachable, versions.LastFetches[FetchableResourceNames.Ships].Outcome);
        Assert.Equal(FetchableResourceFetchOutcome.Unreachable, versions.LastFetches[FetchableResourceNames.Characters].Outcome);
    }

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
