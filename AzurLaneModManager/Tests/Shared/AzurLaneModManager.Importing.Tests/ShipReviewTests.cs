using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Importing.Tests;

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
            .Bundle("Takao - Bunny/painting/unknownship_1");
        ReviewedMod mod = PlanSingleMod(tree);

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
        mod.Draft.ShipIds = [TestShips.Takao, TestShips.Atago];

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
        mod.Draft.ShipIds = shipIds.ToList();

        Assert.Empty(Validate(mod));
    }

    // A mod the user leaves out is not checked at all.
    [Fact]
    public void ASkinWithoutAShipThatIsLeftOutHasNoProblem()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao - Bunny/painting/unknownship_1");
        ReviewedMod mod = PlanSingleMod(tree);
        mod.IsIncluded = false;

        Assert.Empty(Validate(mod));
    }

    private static ReviewedMod PlanSingleMod(DirectoryTreeBuilder tree) =>
        new ReviewedMod(Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShips.Index, null, TestContext.Current.CancellationToken).Mods));

    private IReadOnlyList<ModReviewProblem> Validate(ReviewedMod mod) =>
        _validator.Validate([mod], []).Single();
}
