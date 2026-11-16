using System.Text;
using AzurLaneModManager.Api.Ships;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.FetchableResources;

public sealed class FetchableResourceVersionsTests
{
    [Fact]
    public async Task TellsAnEmptyVersionForAResourceNotFetchedYet()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        FetchableResourceVersions versions = await GetVersionsAsync(host);

        Assert.Equal(string.Empty, versions.Versions[FetchableResourceNames.Ships]);
    }

    [Fact]
    public async Task TellsNoLastFetchBeforeTheFirstFetch()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        FetchableResourceVersions versions = await GetVersionsAsync(host);

        Assert.Empty(versions.LastFetches);
    }

    [Fact]
    public async Task TellsTheVersionOfTheShipDataItHolds()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        using MemoryStream content = new MemoryStream(Encoding.UTF8.GetBytes("""{ "version": "2026-10-23", "ships": [] }"""));
        await host.Services.GetRequiredService<ShipCatalogService>().ApplyAsync(content, TestContext.Current.CancellationToken);

        FetchableResourceVersions versions = await GetVersionsAsync(host);

        Assert.Equal("2026-10-23", versions.Versions[FetchableResourceNames.Ships]);
    }

    private static async Task<FetchableResourceVersions> GetVersionsAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetFetchableResourceVersionsRequest());

        return await ApiTestHost.ReadJsonAsync<FetchableResourceVersions>(response);
    }
}
