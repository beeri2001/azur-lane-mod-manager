using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Tests;

/// <summary>
/// A mod split off a directory with several skins is named after its ship and skin, not the game's code (user, 2026-11-05).
/// </summary>
public sealed class SplitModNameTests
{
    private const int Takao = 30311;
    private const int Unnamed = 99901;

    private static readonly ShipIndex Ships = new ShipIndex(
    [
        new Ship
        {
            Id = Takao,
            EnglishName = "Takao",
            JapaneseName = "高雄",
            Skins =
            [
                new ShipSkin { Id = 1, ShipId = Takao, PaintingKey = "gaoxiong", Kind = ShipSkinKind.Default, EnglishName = "Takao", JapaneseName = "高雄" },
                new ShipSkin { Id = 2, ShipId = Takao, PaintingKey = "gaoxiong_2", Kind = ShipSkinKind.Skin, EnglishName = "School Romanza?", JapaneseName = "学園ロマンチカ" },
                new ShipSkin { Id = 3, ShipId = Takao, PaintingKey = "gaoxiong_3", Kind = ShipSkinKind.Skin, JapaneseName = "和名の着せ替え" },
                new ShipSkin { Id = 4, ShipId = Takao, PaintingKey = "gaoxiong_4", Kind = ShipSkinKind.Skin },
                new ShipSkin { Id = 5, ShipId = Takao, PaintingKey = "gaoxiong_h", Kind = ShipSkinKind.Oath, EnglishName = "White Oath" },
                new ShipSkin { Id = 6, ShipId = Takao, PaintingKey = "gaoxiong_g", Kind = ShipSkinKind.Retrofit, EnglishName = "Takao (Retrofit)" }
            ]
        },
        new Ship
        {
            Id = Unnamed,
            JapaneseName = "大和",
            Skins =
            [
                new ShipSkin { Id = 7, ShipId = Unnamed, PaintingKey = "dahe", Kind = ShipSkinKind.Default, JapaneseName = "大和" },
                new ShipSkin { Id = 8, ShipId = Unnamed, PaintingKey = "dahe_2", Kind = ShipSkinKind.Skin, JapaneseName = "夏の大和" }
            ]
        }
    ]);

    [Theory]
    [InlineData("gaoxiong_2_tex", "Takao - School Romanza?")]
    [InlineData("gaoxiong_h_tex", "Takao - White Oath")]
    [InlineData("gaoxiong_3_tex", "Takao - 和名の着せ替え")]
    [InlineData("gaoxiong_tex", "Takao")]
    [InlineData("gaoxiong_g_tex", "Takao (Retrofit)")]
    [InlineData("dahe_tex", "大和")]
    [InlineData("dahe_2_tex", "大和 - 夏の大和")]
    public void ASplitModIsNamedAfterItsShipAndSkin(string bundleName, string expectedName) =>
        Assert.Contains(expectedName, PlanDumpWith(bundleName));

    [Theory]
    [InlineData("gaoxiong_4_tex", "Takao - gaoxiong_4")]
    [InlineData("gaoxiong_9_tex", "Takao - gaoxiong_9")]
    public void ASkinWithoutANameKeepsItsCodeAfterItsShip(string bundleName, string expectedName) =>
        Assert.Contains(expectedName, PlanDumpWith(bundleName));

    [Fact]
    public void ABundleOfNoShipKeepsItsCode() =>
        Assert.Contains("lingyangzhe1", PlanDumpWith("lingyangzhe1_tex"));

    [Fact]
    public void ABundleThatIsNotASkinKeepsItsCode()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_2_tex")
            .Bundle("Dump/loadingbg/gaoxiong_2_bg");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, Ships, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Takao - School Romanza?", "gaoxiong_2_bg"], plan.Mods.Select(mod => mod.ModDraft.Name).OrderBy(name => name, StringComparer.Ordinal));
    }

    [Fact]
    public void WithoutShipsASplitModKeepsItsCode()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_2_tex")
            .Bundle("Dump/painting/gaoxiong_h_tex");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        Assert.Equal(["gaoxiong_2", "gaoxiong_h"], plan.Mods.Select(mod => mod.ModDraft.Name).Order());
    }

    [Fact]
    public void LooseGameDirectoriesAreNamedTheSameWay()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("painting/gaoxiong_2_tex")
            .Bundle("painting -New1/gaoxiong_h_tex");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, Ships, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Takao - School Romanza?", "Takao - White Oath"], plan.Mods.Select(mod => mod.ModDraft.Name).Order());
    }

    // The bundle in a dump, next to another skin so the directory is split.
    private static IReadOnlyList<string> PlanDumpWith(string bundleName)
    {
        string otherSkin = bundleName.StartsWith("gaoxiong_h", StringComparison.Ordinal) ? "gaoxiong_2_tex" : "gaoxiong_h_tex";
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"Dump/painting/{bundleName}")
            .Bundle($"Dump/painting/{otherSkin}");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, Ships, null, TestContext.Current.CancellationToken);

        return plan.Mods.Select(mod => mod.ModDraft.Name).ToList();
    }
}
