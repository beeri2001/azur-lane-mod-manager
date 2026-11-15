using AzurLaneModManager.Importing.Reviewing;

namespace AzurLaneModManager.Importing.Tests.Layouts;

public sealed class CommonDirectoryFinderTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "Mods");

    private readonly CommonDirectoryFinder _finder = new CommonDirectoryFinder();

    [Fact]
    public void ItemsSideBySideAreInTheDirectoryThatHoldsThem()
    {
        string? directory = _finder.Find([Path.Combine(Root, "Belfast Mod"), Path.Combine(Root, "bg_10")]);

        Assert.Equal(Root, directory);
    }

    [Fact]
    public void ItemsInDifferentDirectoriesAreInTheDirectoryThatHoldsBoth()
    {
        string? directory = _finder.Find([Path.Combine(Root, "Pack A", "Belfast Mod"), Path.Combine(Root, "Pack B", "Deeper", "bg_10")]);

        Assert.Equal(Root, directory);
    }

    [Fact]
    public void ADirectoryAndAnItemInsideItAreInTheDirectoryThatHoldsTheDirectory()
    {
        string? directory = _finder.Find([Path.Combine(Root, "Pack"), Path.Combine(Root, "Pack", "bg_10")]);

        Assert.Equal(Root, directory);
    }

    [Fact]
    public void LetterCaseDoesNotCount()
    {
        string? directory = _finder.Find([Path.Combine(Root, "Pack", "bg_10"), Path.Combine(Root.ToUpperInvariant(), "PACK", "login")]);

        Assert.Equal(Path.Combine(Root, "Pack"), directory);
    }

    [Fact]
    public void ItemsOnDifferentDrivesAreInNoDirectory()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Drives are Windows' own.");

        string? directory = _finder.Find([@"C:\Mods\bg_10", @"D:\Mods\login"]);

        Assert.Null(directory);
    }
}
