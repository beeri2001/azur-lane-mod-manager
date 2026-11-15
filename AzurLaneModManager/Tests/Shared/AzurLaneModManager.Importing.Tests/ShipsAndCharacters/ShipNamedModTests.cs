using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.ShipsAndCharacters;

/// <summary>
/// Mod directories named after their ship alone, which would give two mods of one import the same name: each gets its skin's name after the ship's, as a mod split
///  from a dump is named, and the user checks it (user, 2026-11-07).
/// </summary>
public sealed class ShipNamedModTests
{
    [Fact]
    public void TwoModsNamedAfterTheirShipGetTheirSkinsNamesAndAreChecked()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Vicksburg/painting/weikesibao_tex")
            .Bundle("Collection/Vicksburg/painting/weikesibao_2_tex");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.Equal(["Vicksburg - Dazzling Diva of the Raceway", "Vicksburg - Default"], mods.Select(mod => mod.ModDraft.Name));
        Assert.All(mods, mod => Assert.Equal([ManualReviewReason.SkinNameAdded], mod.ManualReviewReasons));
    }

    [Fact]
    public void AModWithTheSkinNameAddedNeedsTheUsersCheck()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Vicksburg/painting/weikesibao_tex")
            .Bundle("Collection/Vicksburg/painting/weikesibao_2_tex");

        ReviewedMod mod = new ReviewedMod(Plan(tree).Mods[0]);

        Assert.Equal([ManualReviewReason.SkinNameAdded], mod.CheckReasons);
    }

    // Letter case does not matter, as the review compares names.
    [Fact]
    public void TheShipsNameIsRecognizedWhateverItsLetterCase()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/vicksburg/painting/weikesibao_tex")
            .Bundle("Collection/vicksburg/painting/weikesibao_2_tex");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.Equal(["Vicksburg - Dazzling Diva of the Raceway", "Vicksburg - Default"], mods.Select(mod => mod.ModDraft.Name));
    }

    [Fact]
    public void AModNamedAfterItsShipThatClashesWithNothingKeepsItsName()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Vicksburg/painting/weikesibao_2_tex");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Vicksburg", mod.ModDraft.Name);
        Assert.Empty(mod.ManualReviewReasons);
    }

    // The same skin twice, such as a Live2D version and a static one, still clashes: the user names them apart (user, 2026-11-07).
    [Fact]
    public void TwoModsOfTheSameSkinStillShareTheirName()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Vicksburg/painting/weikesibao_2_tex")
            .Bundle("Collection/Vicksburg/live2d/weikesibao_2");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.All(mods, mod => Assert.Equal("Vicksburg - Dazzling Diva of the Raceway", mod.ModDraft.Name));
        Assert.All(mods, mod => Assert.Equal([ManualReviewReason.NameNotUnique, ManualReviewReason.SkinNameAdded], mod.ManualReviewReasons));
    }

    [Fact]
    public void ClashingNamesThatAreNotTheShipsNameAreLeftAsTheyAre()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Downloads/Belfast Maid/painting/beierfasite_2")
            .Bundle("Collection/Belfast Maid/painting/beierfasite");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.All(mods, mod => Assert.Equal("Belfast Maid", mod.ModDraft.Name));
        Assert.All(mods, mod => Assert.Equal([ManualReviewReason.NameNotUnique], mod.ManualReviewReasons));
    }

    private static ImportPlan Plan(DirectoryTreeBuilder tree) =>
        new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);
}
