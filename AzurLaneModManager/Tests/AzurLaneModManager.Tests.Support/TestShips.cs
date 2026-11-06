using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// A few of the game's ships, with their real ids and names and the painting keys of some of their skins (the skins' own ids are made up, and so are a few keys
///  that follow the game's way of naming them), for the tests that need a ship's id or name, or a skin's painting key.
/// </summary>
public static class TestShips
{
    public const int NorthamptonII = 10326;
    public const int Massachusetts = 10519;
    public const int Belfast = 20212;
    public const int Lion = 20516;
    public const int Albion = 20607;
    public const int Cheshire = 29903;
    public const int Takao = 30311;
    public const int Atago = 30312;
    public const int Taihou = 30707;
    public const int AmagiCv = 30715;
    public const int Akashi = 31201;
    public const int Kashino = 31901;
    public const int Ibuki = 39901;
    public const int AdmiralZenker = 40407;
    public const int Littorio = 60502;
    public const int Chapayev = 70203;
    public const int Alsace = 80503;
    public const int JeanBart = 90501;
    public const int Amity = 960009;

    /// <summary>
    /// The ships above, with their names and the painting keys the tests use.
    /// The import plans only with the game's ships, so every ship whose skins the tests import as skins is here.
    /// </summary>
    public static readonly ShipIndex Index = new ShipIndex(
    [
        CreateShip(NorthamptonII, "Northampton II", "ノーザンプトンⅡ", "beianpudunII", "beianpudunII_2"),
        CreateShip(Massachusetts, "Massachusetts", "マサチューセッツ", "masazhusai", "masazhusai_2"),
        CreateShip(Belfast, "Belfast", "ベルファスト", "beierfasite", "beierfasite_2"),
        CreateShip(Lion, "Lion", "ライオン", "shi", "shi_2"),
        CreateShip(Albion, "Albion", "アルビオン", "aerbien", "aerbien_4"),
        CreateShip(Cheshire, "Cheshire", "チェシャー", "chaijun", "chaijun_3"),
        CreateShip(Takao, "Takao", "高雄", "gaoxiong", "gaoxiong_4", "gaoxiong_4_asmr"),
        CreateShip(Atago, "Atago", "愛宕", "aidang", "aidang_4"),
        CreateShip(Taihou, "Taihou", "大鳳", "dafeng", "dafeng_4"),
        CreateShip(AmagiCv, "Amagi(CV)", "天城(空母)", "tiancheng_cv", "tiancheng_cv_2"),
        CreateShip(Akashi, "Akashi", "明石", "mingshi", "mingshi_h", "mingshi_g", "mingshi_alter", "mingshi_idol", "mingshi_doa", "mingshi_tolove"),
        CreateShip(Kashino, "Kashino", "樫野", "jianye", "jianye_5"),
        CreateShip(Ibuki, "Ibuki", "伊吹", "yichui"),
        CreateShip(AdmiralZenker, "Admiral Zenker", "アドミラル・ツェンカー", "zengkehaijunshangjiang", "zengkehaijunshangjiang_2"),
        CreateShip(Littorio, "Littorio", "リットリオ", "lituoliao", "lituoliao_5"),
        CreateShip(Chapayev, "Chapayev", "チャパエフ", "qiabayefu"),
        CreateShip(Alsace, "Alsace", "アルザス", "aersasi"),
        CreateShip(JeanBart, "Jean Bart", "ジャン・バール", "rangbaer", "rangbaer_3"),
        CreateShip(Amity, "Amity", "アミティ", "hemuhao", "hemuhao_2")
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
