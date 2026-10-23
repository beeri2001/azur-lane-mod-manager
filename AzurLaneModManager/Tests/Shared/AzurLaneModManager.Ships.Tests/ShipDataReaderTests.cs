using System.Text;

namespace AzurLaneModManager.Ships.Tests;

public sealed class ShipDataReaderTests
{
    private const string TwoShips = """
        {
          "version": "2026-10-23",
          "ships": [
            {
              "id": 30311,
              "englishName": "Takao",
              "japaneseName": "高雄",
              "skins": [
                { "id": 303110, "paintingKey": "gaoxiong", "kind": "Default", "englishName": "Takao", "japaneseName": "高雄" },
                { "id": 303114, "paintingKey": "gaoxiong_4", "kind": "Skin", "englishName": "School Romanza", "japaneseName": "学園ロマンチカ" }
              ]
            },
            {
              "id": 40123,
              "englishName": "Z23",
              "japaneseName": "Z23",
              "skins": [
                { "id": 401230, "paintingKey": "z23", "kind": "Default", "englishName": "Z23", "japaneseName": "Z23" },
                { "id": 401239, "paintingKey": "z23_g", "kind": "Retrofit", "englishName": null, "japaneseName": "Z23改" }
              ]
            }
          ]
        }
        """;

    [Fact]
    public async Task ReadsTheVersionAndEveryShipWithItsSkins()
    {
        ShipData data = await ReadAsync(TwoShips);

        Assert.Equal("2026-10-23", data.Version);
        Assert.Equal(new[] { 30311, 40123 }, data.Ships.Select(ship => ship.Id));
        Ship takao = data.Ships[0];
        Assert.Equal("Takao", takao.EnglishName);
        Assert.Equal("高雄", takao.JapaneseName);
        Assert.Equal(new[] { "gaoxiong", "gaoxiong_4" }, takao.Skins.Select(skin => skin.PaintingKey));
        ShipSkin schoolRomanza = takao.Skins[1];
        Assert.Equal(303114, schoolRomanza.Id);
        Assert.Equal(ShipSkinKind.Skin, schoolRomanza.Kind);
        Assert.Equal("School Romanza", schoolRomanza.EnglishName);
        Assert.Equal("学園ロマンチカ", schoolRomanza.JapaneseName);
    }

    [Fact]
    public async Task GivesEachSkinItsShipsIdAndKeepsAMissingName()
    {
        ShipData data = await ReadAsync(TwoShips);

        ShipSkin retrofit = data.Ships[1].Skins[1];

        Assert.Equal(ShipSkinKind.Retrofit, retrofit.Kind);
        Assert.Null(retrofit.EnglishName);
        Assert.All(data.Ships, ship => Assert.All(ship.Skins, skin => Assert.Equal(ship.Id, skin.ShipId)));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "ships": [] }""")]
    [InlineData("""{ "version": "1" }""")]
    [InlineData("""{ "version": "1", "ships": null }""")]
    [InlineData("""{ "version": "1", "ships": [ null ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": null } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ null ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [] }, { "id": 1, "skins": [] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default" }, { "id": 10, "paintingKey": "b", "kind": "Skin" } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "kind": "Default" } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Unknown" } ] } ] }""")]
    public async Task RefusesAFileThatIsNotShipData(string json)
    {
        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        Assert.IsType<InvalidDataException>(exception);
    }

    [Fact]
    public async Task RefusesTwoSkinsWithTheSamePaintingKey()
    {
        const string json = """
            {
              "version": "1",
              "ships": [
                { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default" } ] },
                { "id": 2, "skins": [ { "id": 20, "paintingKey": "a", "kind": "Default" } ] }
              ]
            }
            """;

        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        Assert.IsType<InvalidDataException>(exception);
    }

    private static async Task<ShipData> ReadAsync(string json)
    {
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

        return await new ShipDataReader().ReadAsync(stream, TestContext.Current.CancellationToken);
    }
}
