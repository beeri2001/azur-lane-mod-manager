using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Validation;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Reviewing;

/// <summary>
/// The review of an import: what the user changes on a proposed mod, and the checks before it is uploaded.
/// </summary>
public sealed class ReviewTests
{
    private const string AmagiDirectory = "Amagi(CV) - Throne of Fallen Petals Mod [live2d]";
    private const string AmagiName = "Amagi(CV) - Throne of Fallen Petals Mod";

    private readonly ImportReviewValidator _validator = new ImportReviewValidator(new ModMetadataValidator());

    [Fact]
    public void AProposedModWithAKnownKindAndANewNameIsReady()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        ModReviewState state = GetState(mod, []);

        Assert.Equal(ModReviewState.Ready, state);
    }

    // Its bundle names its game path, which gives its category, so there is nothing to choose.
    [Fact]
    public void ALooseBundleIsReadyAsItsBundlePlacesIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10", "loadingbg/bg_10");
        ReviewedMod mod = PlanSingleMod(tree);

        ModReviewState state = GetState(mod, []);

        Assert.Equal(ModReviewState.Ready, state);
        Assert.Equal(ModConstants.Categories.LoadingScreen, mod.Draft.Category);
        Assert.Equal(["AssetBundles/loadingbg/bg_10"], mod.Draft.FilePaths);
    }

    [Fact]
    public void AModWithFilesLeftOutIsToCheckUntilTheUserApprovesIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2")
            .File($"{AmagiDirectory}/live2d/tiancheng_cv_2_backup");
        ReviewedMod mod = PlanSingleMod(tree);

        ModReviewState stateBefore = GetState(mod, []);
        mod.IsChecked = true;
        ModReviewState stateAfter = GetState(mod, []);

        Assert.Equal([ManualReviewReason.FilesLeftOut], mod.CheckReasons);
        Assert.Equal(ModReviewState.ToCheck, stateBefore);
        Assert.Equal(ModReviewState.Ready, stateAfter);
        Assert.Equal(["AssetBundles/live2d/tiancheng_cv_2"], mod.Draft.FilePaths);
    }

    [Fact]
    public void ANameTakenOnTheModServerIsInvalidWhateverItsCaseAndSpaces()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.Name = $"  {AmagiName.ToUpperInvariant()} ";

        IReadOnlyList<ModReviewProblem> problems = Validate([mod], [AmagiName]).Single();

        Assert.Equal([ModReviewProblem.NameTaken], problems);
    }

    [Fact]
    public void TwoImportedModsWithOneNameAreBothInvalidUntilOneIsLeftOut()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Pack/Takao - Bunny/painting/gaoxiong_4")
            .Bundle("Pack/Atago - Bunny/painting/aidang_4");
        IReadOnlyList<ReviewedMod> mods = PlanMods(tree);
        ReviewedMod keptMod = mods[0];
        ReviewedMod leftOutMod = mods[1];
        keptMod.Draft.Name = "Bunny";
        leftOutMod.Draft.Name = "bunny";

        IReadOnlyList<IReadOnlyList<ModReviewProblem>> problemsBefore = Validate(mods, []);
        leftOutMod.IsIncluded = false;
        IReadOnlyList<IReadOnlyList<ModReviewProblem>> problemsAfter = Validate(mods, []);

        Assert.All(problemsBefore, problems => Assert.Equal([ModReviewProblem.NameUsedTwice], problems));
        Assert.Empty(problemsAfter[0]);
        Assert.Equal(ModReviewState.Excluded, _validator.GetState(leftOutMod, problemsAfter[1]));
    }

    [Fact]
    public void AModWithoutANameIsInvalid()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.Name = "   ";

        IReadOnlyList<ModReviewProblem> problems = Validate([mod], []).Single();

        Assert.Equal([ModReviewProblem.NameMissing], problems);
    }

    [Fact]
    public void AModSplitFromADumpIsToCheckUntilTheUserChecksIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("everything/painting/aerbien_4")
            .Bundle("everything/painting/aerbien_4_tex")
            .Bundle("everything/painting/shi_2_tex");
        ReviewedMod splitMod = PlanMods(tree)[0];

        ModReviewState stateBefore = GetState(splitMod, []);
        splitMod.IsChecked = true;
        ModReviewState stateAfter = GetState(splitMod, []);

        Assert.True(splitMod.NeedsCheck);
        Assert.Equal(ModReviewState.ToCheck, stateBefore);
        Assert.Equal(ModReviewState.Ready, stateAfter);
    }

    // The mod that keeps the name and the preview needs no check; the one with its type added to its name does.
    [Fact]
    public void AModSplitFromAModOfMixedTypesIsToCheckUntilTheUserChecksIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Bundle("Belfast Maid/loadingbg/beierfasite_2");
        IReadOnlyList<ReviewedMod> mods = PlanMods(tree);
        ReviewedMod skin = mods[0];
        ReviewedMod splitMod = mods[1];

        ModReviewState stateBefore = GetState(splitMod, []);
        splitMod.IsChecked = true;
        ModReviewState stateAfter = GetState(splitMod, []);

        Assert.Equal(ModReviewState.Ready, GetState(skin, []));
        Assert.Equal([ManualReviewReason.SplitFromMixedTypeMod], splitMod.CheckReasons);
        Assert.Equal(ModReviewState.ToCheck, stateBefore);
        Assert.Equal(ModReviewState.Ready, stateAfter);
    }

    [Fact]
    public void AModLeftOutHasNoProblems()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10", "loadingbg/bg_10");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.IsIncluded = false;

        IReadOnlyList<ModReviewProblem> problems = Validate([mod], []).Single();

        Assert.Empty(problems);
        Assert.Equal(ModReviewState.Excluded, _validator.GetState(mod, problems));
    }

    [Fact]
    public void TrimmingTheDraftLeavesOutTheSpacesAroundTheName()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.Name = "  Amagi (CV) · Throne of Fallen Petals ";

        mod.TrimDraft();
        ModDraftStart draft = mod.Draft;

        Assert.Equal("Amagi (CV) · Throne of Fallen Petals", draft.Name);
        Assert.Equal(["AssetBundles/live2d/tiancheng_cv_2"], draft.FilePaths);
    }

    private static IReadOnlyList<ReviewedMod> PlanMods(DirectoryTreeBuilder tree)
    {
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        IEnumerable<ReviewedMod> query =
            from proposedMod in plan.Mods
            select new ReviewedMod(proposedMod);

        return query.ToList();
    }

    private static ReviewedMod PlanSingleMod(DirectoryTreeBuilder tree) =>
        Assert.Single(PlanMods(tree));

    private IReadOnlyList<IReadOnlyList<ModReviewProblem>> Validate(IReadOnlyList<ReviewedMod> mods, IReadOnlyCollection<string> takenNames) =>
        _validator.Validate(mods, takenNames);

    private ModReviewState GetState(ReviewedMod mod, IReadOnlyCollection<string> takenNames) =>
        _validator.GetState(mod, Validate([mod], takenNames).Single());
}
