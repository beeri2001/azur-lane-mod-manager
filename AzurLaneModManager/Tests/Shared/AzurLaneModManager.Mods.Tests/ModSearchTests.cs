using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Tests;

public sealed class ModSearchTests
{
    private static readonly Guid ModId = Guid.Parse("3f9a12bc-1111-2222-3333-444455556666");

    private readonly ModSearch _modSearch = new ModSearch();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("throne")]
    [InlineData("THRONE")]
    [InlineData("amagi")]
    [InlineData("skin")]
    [InlineData("live2d")]
    [InlineData("voice")]
    [InlineData("porter")]
    [InlineData("amagi_2")]
    [InlineData("fall")]
    [InlineData("amagi creator")]
    [InlineData("creator amagi")]
    [InlineData("  amagi   creator  ")]
    [InlineData("unicode cafe")]
    [InlineData("ünïcode")]
    public void MatchesAQueryAgainstTheSearchText(string query)
    {
        Mod mod = BuildMod();
        string searchText = _modSearch.BuildSearchText(mod, TestShipsAndCharacters.Index);

        Assert.True(_modSearch.Matches(searchText, query));
    }

    [Theory]
    [InlineData("amagi winter")]
    [InlineData("secret-link")]
    [InlineData("3f9a12bc")]
    [InlineData("belfast")]
    public void DoesNotMatchAQueryForSomethingNotInTheSearchText(string query)
    {
        Mod mod = BuildMod();
        string searchText = _modSearch.BuildSearchText(mod, TestShipsAndCharacters.Index);

        Assert.False(_modSearch.Matches(searchText, query));
    }

    [Fact]
    public void BuildsAnExactSearchTextForAModWithOnlyAName()
    {
        Mod mod = new Mod { Id = Guid.NewGuid(), Name = "Login screen" };

        string searchText = _modSearch.BuildSearchText(mod, TestShipsAndCharacters.Index);

        Assert.Equal("Login screen", searchText);
        Assert.True(_modSearch.Matches(searchText, "login"));
    }

    // A ship the ships do not know (1) has no name to search.
    [Fact]
    public void SearchesTheShipsOfAModByTheirEnglishAndJapaneseNames()
    {
        Mod mod = new Mod { Id = Guid.NewGuid(), Name = "Login screen", ShipOrCharacterIds = [TestShips.Takao, 1, TestShips.Belfast] };

        string searchText = _modSearch.BuildSearchText(mod, TestShipsAndCharacters.Index);

        Assert.Equal("Login screen Takao 高雄 Belfast ベルファスト", searchText);
        Assert.True(_modSearch.Matches(searchText, "高雄 belfast"));
    }

    private static Mod BuildMod() =>
        new Mod
        {
            Id = ModId,
            Name = "Amagi(CV) - Throne of Fallen Petals Mod",
            ShipOrCharacterIds = [TestShips.AmagiCv],
            Category = "skin",
            SubCategory = "live2d",
            Description = "A Live2D skin with new voice lines, Ünïcode café",
            Authors = ["Some Creator", "Porter Name"],
            Source = "https://discord.example/secret-link",
            Files = [new ModFile { TargetPath = "AssetBundles/live2d/amagi_2" }]
        };
}
