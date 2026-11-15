using System.Text;
using AzurLaneModManager.FetchableResources.Reading;
using AzurLaneModManager.Ships.Fetching;
using AzurLaneModManager.Ships.Skins;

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
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": 10 } ] } ] }""")]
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

    [Fact]
    public async Task ReadsWhatASkinHasAndItsMainPaintingKey()
    {
        const string json = """
            {
              "version": "1",
              "ships": [
                {
                  "id": 1,
                  "skins": [
                    { "id": 10, "paintingKey": "a_3", "kind": "Skin", "features": [ "DualForm", "Live2D", "Background" ], "mainPaintingKey": "a_4" },
                    { "id": 11, "paintingKey": "a_4", "kind": "Skin", "features": [ "DualForm", "Dynamic", "Background" ] }
                  ]
                }
              ]
            }
            """;

        ShipData data = await ReadAsync(json);

        ShipSkin firstSkin = data.Ships[0].Skins[0];
        Assert.Equal([ShipSkinFeature.DualForm, ShipSkinFeature.Live2D, ShipSkinFeature.Background], firstSkin.Features);
        Assert.Equal("a_4", firstSkin.MainPaintingKey);
        Assert.Null(data.Ships[0].Skins[1].MainPaintingKey);
    }

    [Fact]
    public async Task ReadsWhetherASkinHasASpineOffset()
    {
        const string json = """
            {
              "version": "1",
              "ships": [
                {
                  "id": 1,
                  "skins": [
                    { "id": 10, "paintingKey": "a", "kind": "Default", "hasSpineOffset": true },
                    { "id": 11, "paintingKey": "a_2", "kind": "Skin", "hasSpineOffset": false },
                    { "id": 12, "paintingKey": "a_3", "kind": "Skin" }
                  ]
                }
              ]
            }
            """;

        ShipData data = await ReadAsync(json);

        Assert.Equal([true, false, false], data.Ships[0].Skins.Select(skin => skin.HasSpineOffset));
    }

    [Fact]
    public async Task ASkinWithoutFeaturesHasNone()
    {
        ShipData data = await ReadAsync(TwoShips);

        Assert.All(data.Ships, ship => Assert.All(ship.Skins, skin => Assert.Empty(skin.Features)));
    }

    [Theory]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "features": [ 1 ] } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "features": null } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "mainPaintingKey": "b" } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "mainPaintingKey": "a" } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "mainPaintingKey": "b" } ] }, { "id": 2, "skins": [ { "id": 20, "paintingKey": "b", "kind": "Default" } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "mainPaintingKey": "b" }, { "id": 11, "paintingKey": "b", "kind": "Skin", "mainPaintingKey": "c" }, { "id": 12, "paintingKey": "c", "kind": "Skin" } ] } ] }""")]
    public async Task RefusesAnUnknownFeatureOrAMainPaintingKeyThatIsNotAnotherMainSkinOfTheShip(string json)
    {
        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        Assert.IsType<InvalidDataException>(exception);
    }

    [Fact]
    public async Task ReadsAFileOfAFormatItKnows()
    {
        const string json = """{ "format": 1, "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default" } ] } ] }""";

        ShipData data = await ReadAsync(json);

        Assert.Equal("a", data.Ships[0].Skins[0].PaintingKey);
    }

    [Fact]
    public async Task RefusesAFileOfANewerFormatAsTooNewEvenWhenItsShapeHasChanged()
    {
        int newerFormat = ShipDataReader.HighestFormat + 1;
        string json = $$"""{ "format": {{newerFormat}}, "release": "1", "vessels": [] }""";

        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        FetchableResourceFormatTooNewException tooNew = Assert.IsType<FetchableResourceFormatTooNewException>(exception);
        Assert.Equal(newerFormat, tooNew.Format);
    }

    [Theory]
    [InlineData("""{ "format": "1", "version": "1", "ships": [] }""")]
    [InlineData("""{ "format": 0, "version": "1", "ships": [] }""")]
    [InlineData("""{ "format": 1.5, "version": "1", "ships": [] }""")]
    [InlineData("""{ "format": null, "version": "1", "ships": [] }""")]
    public async Task RefusesAFormatThatIsNotAPositiveWholeNumber(string json)
    {
        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        Assert.IsType<InvalidDataException>(exception);
    }

    [Fact]
    public async Task ReadsAnUnknownKindAsUnknownAndLeavesOutAnUnknownFeature()
    {
        const string json = """
            {
              "version": "1",
              "ships": [
                {
                  "id": 1,
                  "skins": [
                    { "id": 10, "paintingKey": "a", "kind": "Default" },
                    { "id": 11, "paintingKey": "a_2", "kind": "SomeNewKind", "features": [ "Live2D", "SomeNewFeature", "Live2D,Dynamic", "Background" ] }
                  ]
                }
              ]
            }
            """;

        ShipData data = await ReadAsync(json);

        ShipSkin newSkin = data.Ships[0].Skins[1];
        Assert.Equal(ShipSkinKind.Unknown, newSkin.Kind);
        Assert.Equal([ShipSkinFeature.Live2D, ShipSkinFeature.Background], newSkin.Features);
        Assert.True(data.HasUnknownValues);
    }

    [Theory]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "SomeNewKind" } ] } ] }""")]
    [InlineData("""{ "version": "1", "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "features": [ "SomeNewFeature" ] } ] } ] }""")]
    public async Task OneUnknownValueIsEnoughToHaveUnknownValues(string json)
    {
        ShipData data = await ReadAsync(json);

        Assert.True(data.HasUnknownValues);
    }

    [Fact]
    public async Task AFileOfOnlyKnownValuesHasNoUnknownValuesWhateverItSays()
    {
        const string json = """{ "version": "1", "hasUnknownValues": true, "ships": [ { "id": 1, "skins": [ { "id": 10, "paintingKey": "a", "kind": "Default", "features": [ "Live2D" ] } ] } ] }""";

        ShipData data = await ReadAsync(json);

        Assert.False(data.HasUnknownValues);
    }

    private static async Task<ShipData> ReadAsync(string json)
    {
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

        return await new ShipDataReader().ReadAsync(stream, TestContext.Current.CancellationToken);
    }
}
