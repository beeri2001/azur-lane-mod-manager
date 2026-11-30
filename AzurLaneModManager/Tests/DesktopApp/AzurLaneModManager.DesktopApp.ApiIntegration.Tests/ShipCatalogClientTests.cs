using System.Text;
using AzurLaneModManager.Api.Ships;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Ships.Fetching;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class ShipCatalogClientTests
{
    private const string ShipJson = """
        {
          "version": "2026-10-23",
          "ships": [
            {
              "id": 30311, "englishName": "Takao", "japaneseName": "高雄",
              "skins": [ { "id": 303114, "paintingKey": "gaoxiong_4", "kind": "Skin", "englishName": "School Romanza" } ]
            }
          ]
        }
        """;

    [Fact]
    public async Task GetsTheModServersShipsWithTheirSkins()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.Services.GetRequiredService<ShipCatalogService>().ApplyAsync(new MemoryStream(Encoding.UTF8.GetBytes(ShipJson)), cancellationToken);
        ShipCatalogClient client = new ShipCatalogClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        ShipData data = await client.GetShipsAsync(CreateApi(host), cancellationToken);

        Assert.Equal("2026-10-23", data.Version);
        Ship takao = Assert.Single(data.Ships);
        Assert.Equal((30311, "Takao", "高雄"), (takao.Id, takao.EnglishName, takao.JapaneseName));
        ShipSkin skin = Assert.Single(takao.Skins);
        Assert.Equal((303114, 30311, "gaoxiong_4", ShipSkinKind.Skin), (skin.Id, skin.ShipId, skin.PaintingKey, skin.Kind));
    }

    [Fact]
    public async Task GetsWhatASkinHasAndItsMainPaintingKey()
    {
        const string json = """
            {
              "version": "2026-10-23",
              "ships": [
                {
                  "id": 30311,
                  "skins": [
                    { "id": 303113, "paintingKey": "gaoxiong_3", "kind": "Skin", "features": [ "DualForm", "Live2D" ], "mainPaintingKey": "gaoxiong_4" },
                    { "id": 303114, "paintingKey": "gaoxiong_4", "kind": "Skin", "features": [ "DualForm", "Dynamic" ], "hasSpineOffset": true }
                  ]
                }
              ]
            }
            """;
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.Services.GetRequiredService<ShipCatalogService>().ApplyAsync(new MemoryStream(Encoding.UTF8.GetBytes(json)), cancellationToken);
        ShipCatalogClient client = new ShipCatalogClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        ShipData data = await client.GetShipsAsync(CreateApi(host), cancellationToken);

        Ship ship = Assert.Single(data.Ships);
        ShipSkin skin = ship.Skins[0];
        Assert.Equal([ShipSkinFeature.DualForm, ShipSkinFeature.Live2D], skin.Features);
        Assert.Equal("gaoxiong_4", skin.MainPaintingKey);
        Assert.Equal([false, true], ship.Skins.Select(otherSkin => otherSkin.HasSpineOffset));
    }

    [Fact]
    public async Task GetsNoShipsFromAModServerThatHasNone()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ShipCatalogClient client = new ShipCatalogClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        ShipData data = await client.GetShipsAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Empty(data.Ships);
    }

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
