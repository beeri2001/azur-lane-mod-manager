using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Validation;

namespace AzurLaneModManager.Mods.Tests;

public sealed class ModMetadataValidatorTests
{
    private readonly ModMetadataValidator _validator = new ModMetadataValidator();

    [Fact]
    public void AcceptsANamedMod()
    {
        IReadOnlyList<ModMetadataProblem> problems = _validator.FindProblems("Belfast · Maid");

        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RefusesAModWithoutAName(string name)
    {
        IReadOnlyList<ModMetadataProblem> problems = _validator.FindProblems(name);

        Assert.Equal([ModMetadataProblem.NameMissing], problems);
    }

    [Fact]
    public void ComparesNamesWithoutTheirSpacesAroundAndLetterCase()
    {
        string name = _validator.NormalizeName("  Belfast · Maid ");

        Assert.Equal("Belfast · Maid", name);
        Assert.True(_validator.NameComparer.Equals(name, "BELFAST · MAID"));
        Assert.False(_validator.NameComparer.Equals(name, "Belfast · Maid 2"));
    }

    [Theory]
    [InlineData(ModConstants.Categories.Skin, 0, ModMetadataProblem.ShipMissing)]
    [InlineData(ModConstants.Categories.Skin, 1, null)]
    [InlineData(ModConstants.Categories.Skin, 2, ModMetadataProblem.MoreThanOneShip)]
    [InlineData(ModConstants.Categories.LoadingScreen, 0, null)]
    [InlineData(ModConstants.Categories.LoadingScreen, 3, null)]
    [InlineData(ModConstants.Categories.LoginScreen, 2, null)]
    [InlineData(ModConstants.Categories.StoryPainting, 0, null)]
    [InlineData(ModConstants.Categories.StoryPainting, 2, null)]
    public void ASkinIsForExactlyOneShipAndAnyOtherModForAnyNumber(string category, int shipCount, ModMetadataProblem? expectedProblem)
    {
        List<int> shipIds = Enumerable.Range(1, shipCount).ToList();

        Assert.Equal(expectedProblem, _validator.FindShipProblem(category, shipIds));
    }
}
