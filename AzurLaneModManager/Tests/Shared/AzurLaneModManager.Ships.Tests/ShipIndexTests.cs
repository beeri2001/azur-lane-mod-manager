namespace AzurLaneModManager.Ships.Tests;

public sealed class ShipIndexTests
{
    private readonly ShipIndex _index = new ShipIndex(
    [
        BuildShip(30311, "Takao", "高雄", "gaoxiong", "gaoxiong_4"),
        BuildShip(30701, "Amagi (CV)", "天城(空母)", "tiancheng_cv"),
        BuildShip(40123, "Z23", "Z23", "z23", "z23_g"),
        BuildShip(10501, "Ayanami", "綾波", "linbo"),
        BuildShip(30501, "Nagato", "長門", "changmen"),
        BuildShip(99901, null, "大和", "dahe")
    ]);

    [Fact]
    public void FindsAShipByItsId()
    {
        Assert.Equal("Takao", _index.FindShip(30311)?.EnglishName);
        Assert.Null(_index.FindShip(1));
    }

    [Fact]
    public void FindsASkinByItsPaintingKeyIgnoringCase()
    {
        ShipSkin? skin = _index.FindSkin("GaoXiong_4");

        Assert.NotNull(skin);
        Assert.Equal(30311, skin.ShipId);
        Assert.Equal("gaoxiong_4", skin.PaintingKey);
        Assert.Null(_index.FindSkin("gaoxiong_9"));
    }

    [Fact]
    public void FindsTheFirstSkinOfAShipWithTheSameEnglishName()
    {
        ShipSkin firstState = new ShipSkin { Id = 2, ShipId = 1, PaintingKey = "ship_3", EnglishName = "One Name" };
        ShipSkin secondState = new ShipSkin { Id = 3, ShipId = 1, PaintingKey = "ship_4", EnglishName = "One Name" };
        ShipSkin noName = new ShipSkin { Id = 1, ShipId = 1, PaintingKey = "ship_2" };
        ShipSkin otherShip = new ShipSkin { Id = 4, ShipId = 2, PaintingKey = "other_2", EnglishName = "One Name" };
        ShipIndex index = new ShipIndex(
        [
            new Ship { Id = 1, Skins = [secondState, noName, firstState] },
            new Ship { Id = 2, Skins = [otherShip] }
        ]);

        Assert.Same(firstState, index.FindFirstSkinWithSameName(firstState));
        Assert.Same(firstState, index.FindFirstSkinWithSameName(secondState));
        Assert.Same(noName, index.FindFirstSkinWithSameName(noName));
        Assert.Same(otherShip, index.FindFirstSkinWithSameName(otherShip));
    }

    [Fact]
    public void FindsTheEnglishNameOfAShipOrElseItsJapaneseName()
    {
        Assert.Equal("Takao", _index.FindName(30311));
        Assert.Equal("大和", _index.FindName(99901));
        Assert.Null(_index.FindName(1));
    }

    [Fact]
    public void SearchesTheEnglishAndTheJapaneseNames()
    {
        Assert.Equal(new[] { 30311 }, Search("takao"));
        Assert.Equal(new[] { 30311 }, Search("高雄"));
        Assert.Equal(new[] { 99901 }, Search("大和"));
    }

    [Fact]
    public void SearchIgnoresCaseAndWordOrder() =>
        Assert.Equal(new[] { 30701 }, Search("cv AMAGI"));

    [Fact]
    public void PutsTheShipsWhoseNameStartsWithTheSearchFirst() =>
        Assert.Equal(new[] { 30501, 10501 }, Search("na"));

    [Fact]
    public void AnEmptySearchFindsEveryShipById() =>
        Assert.Equal(new[] { 10501, 30311, 30501, 30701, 40123, 99901 }, Search(" "));

    [Fact]
    public void KeepsTheShipsInTheOrderOfTheirIds() =>
        Assert.Equal(new[] { 10501, 30311, 30501, 30701, 40123, 99901 }, _index.Ships.Select(ship => ship.Id));

    private int[] Search(string text) =>
        _index.Search(text).Select(ship => ship.Id).ToArray();

    private static Ship BuildShip(int id, string? englishName, string japaneseName, params string[] paintingKeys)
    {
        IEnumerable<ShipSkin> skins =
            from paintingKey in paintingKeys.Select((key, index) => (Key: key, Index: index))
            select new ShipSkin
            {
                Id = id * 10 + paintingKey.Index,
                ShipId = id,
                PaintingKey = paintingKey.Key,
                Kind = paintingKey.Index == 0 ? ShipSkinKind.Default : ShipSkinKind.Skin
            };

        return new Ship { Id = id, EnglishName = englishName, JapaneseName = japaneseName, Skins = skins.ToList() };
    }
}
