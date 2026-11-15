using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// A mod directory packed in a directory that holds nothing else but images, such as an inner "mod" directory next to the mod's pictures: the outer directory is
///  the mod, with its name and its images (user, 2026-11-07).
/// Several mod directories of one skin packed so are its variants (user, 2026-11-09).
/// </summary>
public sealed class WrappedModDirectoryTests
{
    [Fact]
    public void AModDirectoryNextToOnlyImagesIsTheModOfTheDirectoryHoldingThem()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/mod/painting/beierfasite_2")
            .Image("Belfast Maid/artwork.png", 900)
            .Image("Belfast Maid/p.png", 200);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid",
            Preview = "Belfast Maid/artwork.png",
            Files = [("Belfast Maid/mod/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/p.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void TheTagsOfTheOuterDirectoryAreLeftOutOfTheName()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid [static]/mod/painting/beierfasite_2")
            .Image("Belfast Maid [static]/artwork.png");

        ProposedMod mod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);

        Assert.Equal("Belfast Maid", mod.ModDraft.Name);
    }

    [Fact]
    public void TwoWrappedModsWithTheSameInnerNameEachGetTheirOuterName()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/mod/painting/beierfasite_2")
            .Image("Belfast Maid/artwork.png")
            .Bundle("Taihou Wedding/mod/painting/dafeng_4")
            .Image("Taihou Wedding/artwork.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Belfast Maid", "Taihou Wedding"], plan.Mods.Select(mod => mod.ModDraft.Name));
        Assert.All(plan.Mods, mod => Assert.Empty(mod.ManualReviewReasons));
    }

    [Fact]
    public void AnImagePlacedInTheInnerDirectoryCanBeThePreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/mod/painting/beierfasite_2")
            .Image("Belfast Maid/mod/artwork.png", 900)
            .Image("Belfast Maid/p.png", 200);

        ProposedMod mod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);

        Assert.Equal(tree.GetFullPath("Belfast Maid/mod/artwork.png"), mod.PreviewImagePath);
    }

    // Such as the sprites extracted from its bundles, which are reported as in a mod directory (user, 2026-11-07).
    [Fact]
    public void ADirectoryWithoutBundlesNextToTheModDirectoryIsReportedAndTheOuterDirectoryIsStillTheMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/mod/painting/beierfasite_2")
            .Image("Belfast Maid/artwork.png")
            .Image("Belfast Maid/Texture2D/beierfasite_2.png")
            .EmptyDirectory("Belfast Maid/old");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid",
            Preview = "Belfast Maid/artwork.png",
            Files = [("Belfast Maid/mod/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ExpectedIssue[] expectedIssues =
        [
            new ExpectedIssue("Belfast Maid/Texture2D", ImportIssueKind.NotRecognized, ImportIssueReason.NoBundles),
            new ExpectedIssue("Belfast Maid/old", ImportIssueKind.Ignored, ImportIssueReason.EmptyDirectory)
        ];
        ImportPlanAssert.Matches(tree, plan, [expectedMod], expectedIssues);
    }

    [Fact]
    public void ADirectoryWithDirectoriesOfItsOwnNextToTheModDirectoryIsNotItsMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Belfast Maid/painting/beierfasite_2")
            .Image("Downloads/artwork.png")
            .Image("Downloads/Pictures/2026/artwork.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Belfast Maid"], plan.Mods.Select(mod => mod.ModDraft.Name));
    }

    // A directory chosen with only a mod directory in it, such as a downloads directory with one mod, does not name the mod.
    [Fact]
    public void ADirectoryWithOnlyAModDirectoryAndNoImageIsNotItsMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Belfast Maid/painting/beierfasite_2");

        ProposedMod mod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);

        Assert.Equal("Belfast Maid", mod.ModDraft.Name);
    }

    [Fact]
    public void ADirectoryWithAFileOtherThanAnImageNextToTheModDirectoryIsNotItsMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Belfast Maid/painting/beierfasite_2")
            .Image("Downloads/artwork.png")
            .Text("Downloads/readme.txt");

        ProposedMod mod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);

        Assert.Equal("Belfast Maid", mod.ModDraft.Name);
    }

    [Fact]
    public void ADirectoryWithTwoModDirectoriesIsNotAMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Belfast Maid/painting/beierfasite_2")
            .Bundle("Downloads/Taihou Wedding/painting/dafeng_4")
            .Image("Downloads/artwork.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Belfast Maid", "Taihou Wedding"], plan.Mods.Select(mod => mod.ModDraft.Name));
    }

    // Whatever the inner directories are named: "pube" next to "v1", or "For Global" next to "For JP" (user, 2026-11-09).
    [Fact]
    public void SeveralModDirectoriesOfOneSkinNextToOnlyImagesAreVariantsOfTheOuterDirectory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Taihou Wedding/pube/painting/dafeng_4")
            .Bundle("Taihou Wedding/pube/shipyardicon/dafeng_4")
            .Bundle("Taihou Wedding/v1/painting/dafeng_4")
            .Image("Taihou Wedding/p.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Taihou Wedding (pube)",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Taihou],
                Layout = ModLayout.Variant,
                Source = "Taihou Wedding/pube",
                Preview = "Taihou Wedding/p.png",
                Files =
                [
                    ("Taihou Wedding/pube/painting/dafeng_4", "AssetBundles/painting/dafeng_4"),
                    ("Taihou Wedding/pube/shipyardicon/dafeng_4", "AssetBundles/shipyardicon/dafeng_4")
                ]
            },
            new ExpectedMod
            {
                Name = "Taihou Wedding (v1)",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Taihou],
                Layout = ModLayout.Variant,
                Source = "Taihou Wedding/v1",
                Preview = "Taihou Wedding/p.png",
                Files = [("Taihou Wedding/v1/painting/dafeng_4", "AssetBundles/painting/dafeng_4")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void AVariantWithAnImageOfItsOwnHasItAsItsPreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/For Global/painting/beierfasite_2")
            .Image("Belfast Maid/For Global/global.png")
            .Bundle("Belfast Maid/For JP/painting/beierfasite_2")
            .Image("Belfast Maid/p.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Belfast Maid (For Global)", "Belfast Maid (For JP)"], plan.Mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal([tree.GetFullPath("Belfast Maid/For Global/global.png"), tree.GetFullPath("Belfast Maid/p.png")], plan.Mods.Select(mod => mod.PreviewImagePath));
    }

    // As for variants named like versions, reading the outer directory again brings back all of them.
    [Fact]
    public void TheVariantsAreImportedAnewFromTheOuterDirectory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/For Global/painting/beierfasite_2")
            .Bundle("Belfast Maid/For JP/painting/beierfasite_2")
            .Image("Belfast Maid/p.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.All(plan.Mods, mod => Assert.Equal(tree.GetFullPath("Belfast Maid"), mod.ReimportDirectoryPath));
    }

    // Such as a downloads directory with two versions of one skin, each named for itself: without an image next to them they stay mods of their own, as a single mod
    //  directory does.
    [Fact]
    public void SeveralModDirectoriesOfOneSkinWithoutAnImageNextToThemAreNoVariants()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Belfast Maid/painting/beierfasite_2")
            .Bundle("Downloads/Belfast Maid Edit/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Belfast Maid", "Belfast Maid Edit"], plan.Mods.Select(mod => mod.ModDraft.Name));
    }

    // Its skins are split as in any dump, each named after its ship and skin.
    [Fact]
    public void AnInnerDirectoryWithSeveralSkinsIsNotWrapped()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Heavy Cruisers/mod/painting/gaoxiong_4")
            .Bundle("Heavy Cruisers/mod/painting/aidang_4")
            .Image("Heavy Cruisers/artwork.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["Atago - aidang_4", "Takao - gaoxiong_4"], plan.Mods.Select(mod => mod.ModDraft.Name));
    }
}
