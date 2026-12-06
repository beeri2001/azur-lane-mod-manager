using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods.Validation;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.ShipsAndCharacters;

/// <summary>
/// The ships of a reviewed mod: a skin is for exactly one ship, any other mod for as many as the user chooses.
/// </summary>
public sealed class ShipReviewTests
{
    private readonly ImportReviewValidator _validator = new ImportReviewValidator(new ModMetadataValidator());

    [Fact]
    public void ASkinWithoutAShipIsInvalid()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao - Bunny/painting/gaoxiong_4");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.ShipOrCharacterIds = [];

        IReadOnlyList<ModReviewProblem> problems = Validate(mod);

        Assert.Equal([ModReviewProblem.ShipMissing], problems);
        Assert.Equal(ModReviewState.Invalid, _validator.GetState(mod, problems));
    }

    [Fact]
    public void ASkinForMoreThanOneShipIsInvalid()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao - Bunny/painting/gaoxiong_4");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.ShipOrCharacterIds = [TestShips.Takao, TestShips.Atago];

        IReadOnlyList<ModReviewProblem> problems = Validate(mod);

        Assert.Equal([ModReviewProblem.MoreThanOneShip], problems);
    }

    [Fact]
    public void ASkinForOneShipHasNoShipProblem()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao - Bunny/painting/gaoxiong_4");
        ReviewedMod mod = PlanSingleMod(tree);

        Assert.Empty(Validate(mod));
    }

    [Theory]
    [InlineData]
    [InlineData(TestShips.Takao)]
    [InlineData(TestShips.Takao, TestShips.Atago, TestShips.Belfast)]
    public void AModThatIsNoSkinMayHaveAnyNumberOfShips(params int[] shipIds)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10", "loadingbg/bg_10");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.ShipOrCharacterIds = shipIds.ToList();

        Assert.Empty(Validate(mod));
    }

    // It is no ship's, so it needs none; the user checks that it is no skin of a ship newer than the ships.
    [Fact]
    public void ACharacterPaintingWithoutAShipIsToCheckUntilTheUserChecksIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Navigator/painting/linghangyuan1_1");
        ReviewedMod mod = PlanSingleMod(tree);

        IReadOnlyList<ModReviewProblem> problemsBefore = Validate(mod);
        ModReviewState stateBefore = _validator.GetState(mod, problemsBefore);
        mod.IsChecked = true;
        ModReviewState stateAfter = _validator.GetState(mod, Validate(mod));

        Assert.Equal([ManualReviewReason.CharacterPainting], mod.CheckReasons);
        Assert.Equal(ModReviewState.ToCheck, stateBefore);
        Assert.Equal(ModReviewState.Ready, stateAfter);
    }

    // A mod the user leaves out is not checked at all.
    [Fact]
    public void ASkinWithoutAShipThatIsLeftOutHasNoProblem()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao - Bunny/painting/gaoxiong_4");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.Draft.ShipOrCharacterIds = [];
        mod.IsIncluded = false;

        Assert.Empty(Validate(mod));
    }

    // Without the test characters, so a character's painting stands for one the data does not know.
    private static ReviewedMod PlanSingleMod(DirectoryTreeBuilder tree) =>
        new ReviewedMod(Assert.Single(TestImportPlanner.Create(TestShips.Index).Plan(tree.RootPath, null, TestContext.Current.CancellationToken).Mods));

    private IReadOnlyList<ModReviewProblem> Validate(ReviewedMod mod) =>
        _validator.Validate([mod], []).Single();
}
