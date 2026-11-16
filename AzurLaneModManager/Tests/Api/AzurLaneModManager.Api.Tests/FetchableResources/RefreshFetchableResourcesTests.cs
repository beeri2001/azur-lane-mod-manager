using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.FetchableResources;

// The test host's client answers as if GitHub could not be reached, so every resource's fetch is unreachable.
public sealed class RefreshFetchableResourcesTests
{
    [Fact]
    public async Task FetchesEveryResourceAndAnswersWithHowEachFetchEnded()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        DateTimeOffset before = DateTimeOffset.UtcNow;

        FetchableResourceVersions versions = await RefreshAsync(host);

        DateTimeOffset after = DateTimeOffset.UtcNow;
        foreach (string name in new[] { FetchableResourceNames.Ships, FetchableResourceNames.Characters })
        {
            FetchableResourceFetch lastFetch = versions.LastFetches[name];
            Assert.Equal(FetchableResourceFetchOutcome.Unreachable, lastFetch.Outcome);
            Assert.InRange(lastFetch.FetchedAt, before, after);
            Assert.Equal(string.Empty, versions.Versions[name]);
        }
    }

    [Fact]
    public async Task TheVersionsTellTheLastFetchAfterwards()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await RefreshAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new GetFetchableResourceVersionsRequest());
        FetchableResourceVersions versions = await ApiTestHost.ReadJsonAsync<FetchableResourceVersions>(response);

        Assert.Equal(FetchableResourceFetchOutcome.Unreachable, versions.LastFetches[FetchableResourceNames.Ships].Outcome);
    }

    private static async Task<FetchableResourceVersions> RefreshAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new RefreshFetchableResourcesRequest());

        return await ApiTestHost.ReadJsonAsync<FetchableResourceVersions>(response);
    }
}
