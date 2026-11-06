using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// A few of the game's ships, with their real ids and names and the painting keys of some of their skins (the skins' own ids are made up), for the tests that need
///  a ship's id or name, or a skin's painting key.
/// </summary>
public static class TestShips
{
    public const int Belfast = 20212;
    public const int Lion = 20516;
    public const int Albion = 20607;
    public const int Takao = 30311;
    public const int Atago = 30312;
    public const int AmagiCv = 30715;
    public const int Littorio = 60502;

    /// <summary>
    /// The ships above, with their names and the painting keys the tests use.
    /// </summary>
    public static readonly ShipIndex Index = new ShipIndex(
    [
        CreateShip(Belfast, "Belfast", "ベルファスト", "beierfasite", "beierfasite_2"),
        CreateShip(Lion, "Lion", "ライオン", "shi", "shi_2"),
        CreateShip(Albion, "Albion", "アルビオン", "aerbien", "aerbien_4"),
        CreateShip(Takao, "Takao", "高雄", "gaoxiong", "gaoxiong_4", "gaoxiong_4_asmr"),
        CreateShip(Atago, "Atago", "愛宕", "aidang", "aidang_4"),
        CreateShip(AmagiCv, "Amagi(CV)", "天城(空母)", "tiancheng_cv", "tiancheng_cv_2"),
        CreateShip(Littorio, "Littorio", "リットリオ", "lituoliao", "lituoliao_5")
    ]);

    // The first painting key is the ship's default look, the others its skins.
    private static Ship CreateShip(int id, string englishName, string japaneseName, params string[] paintingKeys)
    {
        IEnumerable<ShipSkin> skinQuery =
            from paintingKey in paintingKeys.Select((key, index) => (Key: key, Index: index))
            select new ShipSkin
            {
                Id = id * 10 + paintingKey.Index,
                ShipId = id,
                PaintingKey = paintingKey.Key,
                Kind = paintingKey.Index == 0 ? ShipSkinKind.Default : ShipSkinKind.Skin
            };

        return new Ship { Id = id, EnglishName = englishName, JapaneseName = japaneseName, Skins = skinQuery.ToList() };
    }
}
