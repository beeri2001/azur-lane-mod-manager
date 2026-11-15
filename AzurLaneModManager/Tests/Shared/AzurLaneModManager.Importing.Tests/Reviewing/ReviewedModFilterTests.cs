using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Reviewing;

/// <summary>
/// Which mods the import review's list shows: by where a mod stands and by the search.
/// What is imported does not depend on it.
/// </summary>
public sealed class ReviewedModFilterTests
{
    private static readonly IReadOnlySet<ModReviewState> AllStates = new HashSet<ModReviewState> { ModReviewState.Ready, ModReviewState.ToCheck, ModReviewState.Invalid, ModReviewState.Excluded };

    private readonly ReviewedModFilter _filter = new ReviewedModFilter(new ModSearch());

    [Theory]
    [InlineData(ModReviewState.Ready)]
    [InlineData(ModReviewState.ToCheck)]
    [InlineData(ModReviewState.Invalid)]
    [InlineData(ModReviewState.Excluded)]
    public void AModIsShownWhileItsStateIsShown(ModReviewState state)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.True(_filter.IsShown(mod, state, new HashSet<ModReviewState> { state }, string.Empty, TestShipsAndCharacters.Index));
    }

    [Theory]
    [InlineData(ModReviewState.Ready, ModReviewState.ToCheck)]
    [InlineData(ModReviewState.ToCheck, ModReviewState.Invalid)]
    [InlineData(ModReviewState.Invalid, ModReviewState.Ready)]
    [InlineData(ModReviewState.Excluded, ModReviewState.Ready)]
    [InlineData(ModReviewState.Ready, ModReviewState.Excluded)]
    public void AModIsHiddenWhileOnlyAnotherStateIsShown(ModReviewState state, ModReviewState shownState)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.False(_filter.IsShown(mod, state, new HashSet<ModReviewState> { shownState }, string.Empty, TestShipsAndCharacters.Index));
    }

    [Fact]
    public void SeveralStatesCanShowTogether()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);
        HashSet<ModReviewState> shownStates = [ModReviewState.Ready, ModReviewState.Invalid];

        Assert.True(_filter.IsShown(mod, ModReviewState.Ready, shownStates, string.Empty, TestShipsAndCharacters.Index));
        Assert.True(_filter.IsShown(mod, ModReviewState.Invalid, shownStates, string.Empty, TestShipsAndCharacters.Index));
        Assert.False(_filter.IsShown(mod, ModReviewState.ToCheck, shownStates, string.Empty, TestShipsAndCharacters.Index));
    }

    [Theory]
    [InlineData(ModReviewState.Ready)]
    [InlineData(ModReviewState.ToCheck)]
    [InlineData(ModReviewState.Invalid)]
    [InlineData(ModReviewState.Excluded)]
    public void NoModIsShownWhileNoStateIsShown(ModReviewState state)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.False(_filter.IsShown(mod, state, new HashSet<ModReviewState>(), string.Empty, TestShipsAndCharacters.Index));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("AMAGI MOD")]
    [InlineData("mod amagi")]
    [InlineData("tiancheng_cv_2")]
    [InlineData("live2d")]
    public void TheSearchFindsAModByItsTexts(string query)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.True(_filter.IsShown(mod, ModReviewState.Ready, AllStates, query, TestShipsAndCharacters.Index));
    }

    [Fact]
    public void TheSearchFindsAModByItsShipsNames()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Some Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.ShipOrCharacterIds = [TestShips.Belfast];

        Assert.True(_filter.IsShown(mod, ModReviewState.Ready, AllStates, "belfast", TestShipsAndCharacters.Index));
        Assert.True(_filter.IsShown(mod, ModReviewState.Ready, AllStates, "ベルファスト", TestShipsAndCharacters.Index));
    }

    [Fact]
    public void TheSearchHidesAModThatDoesNotMatch()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.False(_filter.IsShown(mod, ModReviewState.Ready, AllStates, "belfast", TestShipsAndCharacters.Index));
    }

    [Fact]
    public void AModHasToPassBothTheStateAndTheSearch()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.False(_filter.IsShown(mod, ModReviewState.Ready, new HashSet<ModReviewState> { ModReviewState.Invalid }, "amagi", TestShipsAndCharacters.Index));
    }

    private static ReviewedMod PlanSingleMod(DirectoryTreeBuilder tree)
    {
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);
        return new ReviewedMod(Assert.Single(plan.Mods));
    }
}
