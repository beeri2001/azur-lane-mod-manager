using AzurLaneModManager.Mods;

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
    [InlineData("bunny")]
    [InlineData("amagi_2")]
    [InlineData("fall")]
    [InlineData("amagi bunny")]
    [InlineData("bunny amagi")]
    [InlineData("  amagi   bunny  ")]
    [InlineData("unicode cafe")]
    [InlineData("ünïcode")]
    public void MatchesAQueryAgainstTheSearchText(string query)
    {
        Mod mod = BuildMod();
        string searchText = _modSearch.BuildSearchText(mod);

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
        string searchText = _modSearch.BuildSearchText(mod);

        Assert.False(_modSearch.Matches(searchText, query));
    }

    [Fact]
    public void BuildsAnExactSearchTextForAModWithOnlyAName()
    {
        Mod mod = new Mod { Id = Guid.NewGuid(), Name = "Login screen" };

        string searchText = _modSearch.BuildSearchText(mod);

        Assert.Equal("Login screen", searchText);
        Assert.True(_modSearch.Matches(searchText, "login"));
    }

    private static Mod BuildMod() =>
        new Mod
        {
            Id = ModId,
            Name = "Amagi(CV) - Throne of Fallen Petals Mod",
            CharacterOrShip = "Amagi(CV)",
            Category = "skin",
            SubCategory = "live2d",
            Description = "A Live2D skin with new voice lines, Ünïcode café",
            Authors = ["Some Creator", "Porter Name"],
            Tags = ["summer", "bunny"],
            Source = "https://discord.example/secret-link",
            Files = [new ModFile { TargetPath = "AssetBundles/live2d/amagi_2" }]
        };
}
