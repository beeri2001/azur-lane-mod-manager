using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Mods.Tests;

public sealed class ModMetadataValidatorTests
{
    private readonly ModMetadataValidator _validator = new ModMetadataValidator();

    [Theory]
    [InlineData(ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Static)]
    [InlineData(ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Dynamic)]
    [InlineData(ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Live2D)]
    [InlineData(ModConstants.Categories.LoadingScreen, null)]
    [InlineData(ModConstants.Categories.LoginScreen, null)]
    public void AcceptsANamedModOfAKnownKind(string category, string? subCategory)
    {
        IReadOnlyList<ModMetadataProblem> problems = _validator.FindProblems("Belfast · Maid", category, subCategory);

        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RefusesAModWithoutAName(string name)
    {
        IReadOnlyList<ModMetadataProblem> problems = _validator.FindProblems(name, ModConstants.Categories.LoadingScreen, null);

        Assert.Equal([ModMetadataProblem.NameMissing], problems);
    }

    [Theory]
    [InlineData("", null, ModMetadataProblem.CategoryMissing)]
    [InlineData("background", null, ModMetadataProblem.CategoryUnknown)]
    [InlineData(ModConstants.Categories.Skin, null, ModMetadataProblem.SubCategoryMissing)]
    [InlineData(ModConstants.Categories.Skin, "animated", ModMetadataProblem.SubCategoryUnknown)]
    [InlineData(ModConstants.Categories.LoadingScreen, ModConstants.SkinSubCategories.Static, ModMetadataProblem.SubCategoryUnknown)]
    public void NamesWhatIsWrongWithTheKind(string category, string? subCategory, ModMetadataProblem expectedProblem)
    {
        IReadOnlyList<ModMetadataProblem> problems = _validator.FindProblems("Belfast · Maid", category, subCategory);

        Assert.Equal([expectedProblem], problems);
    }

    [Fact]
    public void TellsANameMissingAndAWrongKindBothApart()
    {
        IReadOnlyList<ModMetadataProblem> problems = _validator.FindProblems(" ", ModConstants.Categories.Skin, null);

        Assert.Equal([ModMetadataProblem.NameMissing, ModMetadataProblem.SubCategoryMissing], problems);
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
    public void ASkinIsForExactlyOneShipAndAnyOtherModForAnyNumber(string category, int shipCount, ModMetadataProblem? expectedProblem)
    {
        List<int> shipIds = Enumerable.Range(1, shipCount).ToList();

        Assert.Equal(expectedProblem, _validator.FindShipProblem(category, shipIds));
    }
}
