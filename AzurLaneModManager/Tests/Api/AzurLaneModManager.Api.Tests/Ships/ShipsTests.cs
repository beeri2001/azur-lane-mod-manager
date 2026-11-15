using System.Text;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Api.Ships;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Ships;
using AzurLaneModManager.Ships.Fetching;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Ships;

public sealed class ShipsTests
{
    [Fact]
    public async Task IsTheFetchableResourceShipsJson()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        ShipCatalogService service = host.Services.GetRequiredService<ShipCatalogService>();

        Assert.Equal("ships.json", service.FileName);
    }

    [Fact]
    public async Task ServesNoShipsBeforeAnyWereFetched()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        ShipData served = await GetShipsAsync(host);

        Assert.Equal(string.Empty, served.Version);
        Assert.Empty(served.Ships);
    }

    [Fact]
    public async Task ServesTheShipsOfAFetchedFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        bool isStored = await ApplyAsync(host, BuildJson("2026-10-23", 30311, 40123));
        ShipData served = await GetShipsAsync(host);

        Assert.True(isStored);
        Assert.Equal("2026-10-23", served.Version);
        Assert.Equal(new[] { 30311, 40123 }, served.Ships.Select(ship => ship.Id));
        ShipSkin skin = Assert.Single(served.Ships[0].Skins);
        Assert.Equal("ship_30311", skin.PaintingKey);
        Assert.Equal(ShipSkinKind.Default, skin.Kind);
        Assert.Equal(30311, skin.ShipId);
    }

    [Fact]
    public async Task ReplacesItsShipsWithAnotherVersion()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1, 2));

        bool isStored = await ApplyAsync(host, BuildJson("2", 2, 3));
        ShipData served = await GetShipsAsync(host);

        Assert.True(isStored);
        Assert.Equal("2", served.Version);
        Assert.Equal(new[] { 2, 3 }, served.Ships.Select(ship => ship.Id));
    }

    [Fact]
    public async Task KeepsItsShipsWhenTheVersionIsTheSame()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1));

        bool isStored = await ApplyAsync(host, BuildJson("1", 1, 2));
        ShipData served = await GetShipsAsync(host);

        Assert.False(isStored);
        Assert.Equal(1, Assert.Single(served.Ships).Id);
    }

    [Fact]
    public async Task RefusesAFileThatIsNotShipDataAndKeepsItsShips()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1));

        Exception? exception = await Record.ExceptionAsync(() => ApplyAsync(host, "<html>not ship data</html>"));
        ShipData served = await GetShipsAsync(host);

        Assert.IsType<InvalidDataException>(exception);
        Assert.Equal("1", served.Version);
        Assert.Equal(1, Assert.Single(served.Ships).Id);
    }

    [Fact]
    public async Task RefusesAFileOfANewerFormatAsTooNewAndKeepsItsShips()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1));

        Exception? exception = await Record.ExceptionAsync(() => ApplyAsync(host, $$"""{ "format": {{ShipDataReader.HighestFormat + 1}}, "version": "2", "ships": [] }"""));
        ShipData served = await GetShipsAsync(host);

        FetchableResourceTooNewException tooNew = Assert.IsType<FetchableResourceTooNewException>(exception);
        Assert.Equal("ships.json", tooNew.FileName);
        Assert.Equal("1", served.Version);
        Assert.Equal(1, Assert.Single(served.Ships).Id);
    }

    [Fact]
    public async Task ServesAKindItDoesNotKnowAsUnknownAndSaysTheDataHadUnknownValues()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        await ApplyAsync(host, BuildJson("1", "SomeNewKind", 1));
        ShipData served = await GetShipsAsync(host);

        Assert.True(served.HasUnknownValues);
        Assert.Equal(ShipSkinKind.Unknown, Assert.Single(Assert.Single(served.Ships).Skins).Kind);
    }

    // After an update, the Api may know the values an earlier build did not.
    [Fact]
    public async Task ReadsACopyWithUnknownValuesAgainEvenOfTheSameVersion()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", "SomeNewKind", 1));

        bool isStoredAgain = await ApplyAsync(host, BuildJson("1", "Default", 1, 2));
        bool isStoredOnceKnown = await ApplyAsync(host, BuildJson("1", "Default", 1, 2));
        ShipData served = await GetShipsAsync(host);

        Assert.True(isStoredAgain);
        Assert.False(isStoredOnceKnown);
        Assert.False(served.HasUnknownValues);
        Assert.Equal(new[] { 1, 2 }, served.Ships.Select(ship => ship.Id));
        Assert.Equal(ShipSkinKind.Default, served.Ships[0].Skins[0].Kind);
    }

    private static async Task<bool> ApplyAsync(ApiTestHost host, string json)
    {
        using MemoryStream content = new MemoryStream(Encoding.UTF8.GetBytes(json));

        return await host.Services.GetRequiredService<ShipCatalogService>().ApplyAsync(content, TestContext.Current.CancellationToken);
    }

    private static async Task<ShipData> GetShipsAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetShipsRequest());

        return await ApiTestHost.ReadJsonAsync<ShipData>(response);
    }

    // Ship data with one default skin per ship, named after the ship's id.
    private static string BuildJson(string version, params int[] shipIds) =>
        BuildJson(version, "Default", shipIds);

    // Ship data with one skin of the kind per ship, named after the ship's id.
    private static string BuildJson(string version, string kind, params int[] shipIds)
    {
        IEnumerable<string> ships =
            from shipId in shipIds
            select $$"""{ "id": {{shipId}}, "englishName": "Ship {{shipId}}", "skins": [ { "id": {{shipId * 10}}, "paintingKey": "ship_{{shipId}}", "kind": "{{kind}}" } ] }""";

        return $$"""{ "version": "{{version}}", "ships": [ {{string.Join(", ", ships)}} ] }""";
    }
}
