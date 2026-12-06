using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.ShipsAndCharacters;

public sealed class CharacterImportTests
{
    // A character's paintings of several stages are one mod: the data links them all to the character.
    [Fact]
    public void ACharactersPaintingsAreOneCharacterPaintingOfThatCharacter()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Project Identity Explorer/painting/tansuozhe1_1")
            .Bundle("Project Identity Explorer/painting/tansuozhe1_1_tex")
            .Bundle("Project Identity Explorer/painting/tansuozhe21_2")
            .Bundle("Project Identity Explorer/painting/tansuozhe21_2_tex")
            .Bundle("Project Identity Explorer/shipyardicon/tansuozhe21_2");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal(ModConstants.Categories.CharacterPainting, mod.ModDraft.Category);
        Assert.Equal([TestCharacters.Explorer], mod.ModDraft.ShipOrCharacterIds);
        Assert.Empty(mod.ManualReviewReasons);
        Assert.Equal(5, mod.Files.Count);
    }

    [Fact]
    public void AnOutfitIsACharacterPaintingOfItsCharacter()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Explorer Closeness on a Holiday/painting/tansuozhe_2")
            .Bundle("Explorer Closeness on a Holiday/painting/tansuozhe_2_tex")
            .Bundle("Explorer Closeness on a Holiday/painting/tansuozhe_2_n_rw_tex");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal(ModConstants.Categories.CharacterPainting, mod.ModDraft.Category);
        Assert.Equal([TestCharacters.Explorer], mod.ModDraft.ShipOrCharacterIds);
        Assert.Empty(mod.ManualReviewReasons);
    }

    // A dump splits as a ship's skins do: the character's own paintings, and each outfit.
    [Fact]
    public void ADumpSplitsIntoTheCharacterAndEachOutfitNamedAfterTheCharacter()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_4_tex")
            .Bundle("Dump/painting/tansuozhe1_1_tex")
            .Bundle("Dump/painting/tansuozhe21_2_tex")
            .Bundle("Dump/painting/tansuozhe_2_tex")
            .Bundle("Dump/painting/linghangyuan3_2_tex");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.Equal(
            ["Explorer", "Explorer - Closeness on a Holiday", "TB - Data Set: My Countless Selves", "Takao - gaoxiong_4"],
            mods.Select(mod => mod.ModDraft.Name).Order(StringComparer.Ordinal));
        ProposedMod explorer = mods.Single(mod => mod.ModDraft.Name == "Explorer");
        Assert.Equal(ModConstants.Categories.CharacterPainting, explorer.ModDraft.Category);
        Assert.Equal([TestCharacters.Explorer], explorer.ModDraft.ShipOrCharacterIds);
        Assert.Equal([ManualReviewReason.SplitFromDump], explorer.ManualReviewReasons);
        Assert.Equal(2, explorer.Files.Count);
        ProposedMod outfit = mods.Single(mod => mod.ModDraft.Name == "TB - Data Set: My Countless Selves");
        Assert.Equal([TestCharacters.TB], outfit.ModDraft.ShipOrCharacterIds);
    }

    // A stage the data does not list stays a character painting to check, next to the character's paintings it knows.
    [Fact]
    public void APaintingTheDataDoesNotListStaysACharacterPaintingToCheck()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/tansuozhe1_1_tex")
            .Bundle("Dump/painting/tansuozhe41_1_tex");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.Equal(["Explorer", "tansuozhe41"], mods.Select(mod => mod.ModDraft.Name).Order(StringComparer.Ordinal));
        ProposedMod unknown = mods.Single(mod => mod.ModDraft.Name == "tansuozhe41");
        Assert.Empty(unknown.ModDraft.ShipOrCharacterIds);
        Assert.Equal([ManualReviewReason.SplitFromDump, ManualReviewReason.CharacterPainting], unknown.ManualReviewReasons);
    }

    // A painting of a character the data does not know, such as one the game added after the list was published, is a character painting to check.
    [Fact]
    public void APaintingOfACharacterTheDataDoesNotKnowIsACharacterPaintingToCheck()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Explorer/painting/tansuozhe1_1_tex");

        ProposedMod mod = Assert.Single(TestImportPlanner.Create(TestShips.Index).Plan(tree.RootPath, null, TestContext.Current.CancellationToken).Mods);

        Assert.Empty(mod.ModDraft.ShipOrCharacterIds);
        Assert.Equal([ManualReviewReason.CharacterPainting], mod.ManualReviewReasons);
    }

    // A dump's image named after the character goes with the character's mod.
    [Fact]
    public void ADumpsImageNamedAfterTheCharacterIsItsModsPreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_4_tex")
            .Bundle("Dump/painting/tansuozhe1_1_tex")
            .Image("Dump/Explorer.png");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        ProposedMod explorer = mods.Single(mod => mod.ModDraft.Name == "Explorer");
        Assert.EndsWith("Explorer.png", explorer.PreviewImagePath);
    }

    private static ImportPlan Plan(DirectoryTreeBuilder tree) =>
        TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);
}
