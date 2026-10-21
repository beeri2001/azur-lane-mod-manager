using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Tests;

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

    [Fact]
    public void ALooseBundleIsInvalidUntilItsGameDirectoryIsChosenWhichSuggestsItsCategory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10");
        ReviewedMod mod = PlanSingleMod(tree);

        IReadOnlyList<ModReviewProblem> problemsBefore = Validate([mod], []).Single();
        mod.ChooseGameDirectory("LoadingBG");
        IReadOnlyList<ModReviewProblem> problemsAfter = Validate([mod], []).Single();
        ModDraftStart draft = mod.Draft;

        Assert.Equal([ModReviewProblem.CategoryMissing, ModReviewProblem.GameDirectoryMissing], problemsBefore);
        Assert.Empty(problemsAfter);
        Assert.Equal("loadingbg", mod.ChosenGameDirectory);
        Assert.Equal(ModConstants.Categories.LoadingScreen, draft.Category);
        Assert.Null(draft.SubCategory);
        Assert.Equal(["AssetBundles/loadingbg/bg_10"], draft.FilePaths);
    }

    [Fact]
    public void ALooseLoginBundleIsSuggestedAsALoginScreen()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/login_260924");
        ReviewedMod mod = PlanSingleMod(tree);

        mod.ChooseGameDirectory("loadingbg");

        Assert.Equal(ModConstants.Categories.LoginScreen, mod.Draft.Category);
    }

    [Fact]
    public void ALooseBundleInAPaintingDirectoryIsSuggestedAsAStaticSkin()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/beianpudunii_2");
        ReviewedMod mod = PlanSingleMod(tree);

        mod.ChooseGameDirectory("painting");

        Assert.Equal(ModConstants.Categories.Skin, mod.Draft.Category);
        Assert.Equal(ModConstants.SkinSubCategories.Static, mod.Draft.SubCategory);
    }

    [Fact]
    public void ChoosingAnUnknownGameDirectoryIsRefused()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.Throws<ArgumentException>(() => mod.ChooseGameDirectory("shipyardicom"));
    }

    [Fact]
    public void ChoosingAGameDirectoryForAModWhoseFilesAreAllPlacedIsRefused()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.Throws<InvalidOperationException>(() => mod.ChooseGameDirectory("painting"));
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
            .Bundle("everything/painting/shi_2");
        ReviewedMod splitMod = PlanMods(tree)[0];

        ModReviewState stateBefore = GetState(splitMod, []);
        splitMod.IsChecked = true;
        ModReviewState stateAfter = GetState(splitMod, []);

        Assert.True(splitMod.NeedsCheck);
        Assert.Equal(ModReviewState.ToCheck, stateBefore);
        Assert.Equal(ModReviewState.Ready, stateAfter);
    }

    [Theory]
    [InlineData("", null, ModReviewProblem.CategoryMissing)]
    [InlineData("background", null, ModReviewProblem.CategoryUnknown)]
    [InlineData("skin", null, ModReviewProblem.SubCategoryMissing)]
    [InlineData("skin", "animated", ModReviewProblem.SubCategoryUnknown)]
    [InlineData("loading-screen", "static", ModReviewProblem.SubCategoryUnknown)]
    public void AnUnknownOrIncompleteKindIsInvalid(string category, string? subCategory, ModReviewProblem expectedProblem)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.Category = category;
        mod.Draft.SubCategory = subCategory;

        IReadOnlyList<ModReviewProblem> problems = Validate([mod], []).Single();

        Assert.Equal([expectedProblem], problems);
    }

    [Fact]
    public void AModLeftOutHasNoProblems()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.IsIncluded = false;

        IReadOnlyList<ModReviewProblem> problems = Validate([mod], []).Single();

        Assert.Empty(problems);
        Assert.Equal(ModReviewState.Excluded, _validator.GetState(mod, problems));
    }

    [Fact]
    public void TrimmingTheDraftLeavesOutTheSpacesAroundTheNameAndAnEmptyShip()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.Name = "  Amagi (CV) · Throne of Fallen Petals ";
        mod.Draft.CharacterOrShip = "  ";

        mod.TrimDraft();
        ModDraftStart draft = mod.Draft;

        Assert.Equal("Amagi (CV) · Throne of Fallen Petals", draft.Name);
        Assert.Null(draft.CharacterOrShip);
        Assert.Equal(["live2d"], draft.Tags);
        Assert.Equal(["AssetBundles/live2d/tiancheng_cv_2"], draft.FilePaths);
    }

    [Fact]
    public void AModWithAFileThatIsNotABundleIsInvalidAndStaysSoWhenItsGameDirectoryIsChosen()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10");
        ReviewedMod mod = PlanSingleMod(tree);

        mod.MarkNotBundles([mod.Files.Single().SourcePath.ToUpperInvariant()]);
        mod.ChooseGameDirectory("loadingbg");
        ModReviewState state = GetState(mod, []);

        Assert.Equal([ModReviewProblem.FileNotBundle], Validate([mod], []).Single());
        Assert.Equal(ModReviewState.Invalid, state);
    }

    private static IReadOnlyList<ReviewedMod> PlanMods(DirectoryTreeBuilder tree)
    {
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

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
