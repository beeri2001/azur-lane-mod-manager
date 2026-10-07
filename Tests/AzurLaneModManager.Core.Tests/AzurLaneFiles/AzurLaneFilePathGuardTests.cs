using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.Core.Tests.AzurLaneFiles;

public sealed class AzurLaneFilePathGuardTests
{
    private const string Root = "/storage/emulated/0/Android/data/com.example.game/files";

    [Theory]
    [InlineData(Root, Root)]
    [InlineData(Root + "/x", Root + "/x")]
    [InlineData(Root + "//x/", Root + "/x")]
    public void ValidateReturnsTheNormalizedPathWhenItIsAllowed(string path, string expectedNormalizedPath)
    {
        AzurLaneFilePathGuard guard = new AzurLaneFilePathGuard(Root);

        string normalizedPath = guard.Validate(path);

        Assert.Equal(expectedNormalizedPath, normalizedPath);
    }

    [Theory]
    [InlineData(Root + "2/x")]
    [InlineData("/outside/path")]
    [InlineData("")]
    [InlineData("relative/path")]
    [InlineData(Root + "/has\0null")]
    [InlineData(Root + "/./x")]
    [InlineData(Root + "/../x")]
    [InlineData(Root + "/x/../y")]
    public void ValidateThrowsForADisallowedPath(string path)
    {
        AzurLaneFilePathGuard guard = new AzurLaneFilePathGuard(Root);

        Assert.Throws<AzurLaneFilePathNotAllowedException>(() => guard.Validate(path));
    }

    [Fact]
    public void ValidateForChangeThrowsForTheRootItselfAndReturnsPathsInsideIt()
    {
        AzurLaneFilePathGuard guard = new AzurLaneFilePathGuard(Root);

        Assert.Throws<AzurLaneFilePathNotAllowedException>(() => guard.ValidateForChange(Root));

        string normalizedPath = guard.ValidateForChange(Root + "/x");

        Assert.Equal(Root + "/x", normalizedPath);
    }
}
