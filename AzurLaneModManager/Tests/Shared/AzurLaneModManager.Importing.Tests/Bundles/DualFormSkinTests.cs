using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Bundles;

/// <summary>
/// A skin the game lists twice, such as a Dual-Form skin (user, 2026-11-05): two painting keys the game links are one skin, and their bundles are one mod, under
///  the key the game calls the main one.
/// </summary>
public sealed class DualFormSkinTests
{
    private const int SovetskySoyuz = 70502;
    private const int Takao = 30311;

    private static readonly ShipIndex Ships = new ShipIndex(
    [
        new Ship
        {
            Id = SovetskySoyuz,
            EnglishName = "Sovetsky Soyuz",
            Skins =
            [
                new ShipSkin { Id = 705020, ShipId = SovetskySoyuz, PaintingKey = "suweiaitongmengNew", Kind = ShipSkinKind.Default, EnglishName = "Sovetsky Soyuz" },
                new ShipSkin { Id = 705021, ShipId = SovetskySoyuz, PaintingKey = "suweiaitongmeng_2", Kind = ShipSkinKind.Skin, EnglishName = "Skyfall Agent" },
                new ShipSkin { Id = 705022, ShipId = SovetskySoyuz, PaintingKey = "suweiaitongmeng_3", Kind = ShipSkinKind.Skin, EnglishName = "Stringed Interrogation", MainPaintingKey = "suweiaitongmeng_4" },
                new ShipSkin { Id = 705023, ShipId = SovetskySoyuz, PaintingKey = "suweiaitongmeng_4", Kind = ShipSkinKind.Skin, EnglishName = "Stringed Interrogation" }
            ]
        },
        new Ship
        {
            Id = Takao,
            EnglishName = "Takao",
            Skins = [new ShipSkin { Id = 303110, ShipId = Takao, PaintingKey = "gaoxiong", Kind = ShipSkinKind.Default, EnglishName = "Takao" }]
        }
    ]);

    [Fact]
    public void BothFormsOfASkinInADirectoryAreOneMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Soyuz Stringed/painting/suweiaitongmeng_3")
            .Bundle("Soyuz Stringed/painting/suweiaitongmeng_3_tex")
            .Bundle("Soyuz Stringed/painting/suweiaitongmeng_4_tex")
            .Bundle("Soyuz Stringed/spinepainting/suweiaitongmeng_4")
            .Bundle("Soyuz Stringed/spinepainting/suweiaitongmeng_4_res");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Soyuz Stringed", mod.ModDraft.Name);
        Assert.Equal(ModLayout.ModDirectory, mod.Layout);
        Assert.Equal(5, mod.Files.Count);
        Assert.Equal([SovetskySoyuz], mod.ModDraft.ShipOrCharacterIds);
        Assert.Equal("dynamic", mod.ModDraft.SubCategory);
    }

    [Fact]
    public void InADumpBothFormsOfASkinAreOneMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/suweiaitongmeng_3_tex")
            .Bundle("Dump/painting/suweiaitongmeng_4_tex")
            .Bundle("Dump/painting/suweiaitongmeng_2_tex")
            .Bundle("Dump/painting/gaoxiong_tex");

        List<ProposedMod> mods = Plan(tree).Mods.OrderBy(mod => mod.ModDraft.Name).ToList();

        Assert.Equal(["Sovetsky Soyuz - Skyfall Agent", "Sovetsky Soyuz - Stringed Interrogation", "Takao - Default"], mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal([1, 2, 1], mods.Select(mod => mod.Files.Count));
    }

    private static ImportPlan Plan(DirectoryTreeBuilder tree) =>
        new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.WithShips(Ships), null, TestContext.Current.CancellationToken);
}
