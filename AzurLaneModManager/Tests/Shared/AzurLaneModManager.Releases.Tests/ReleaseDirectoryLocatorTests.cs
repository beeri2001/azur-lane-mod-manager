using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Releases.Tests;

public sealed class ReleaseDirectoryLocatorTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    [Theory]
    [InlineData(LaunchedProgram.ModServer, "Api", "AzurLaneModManager - Api.exe")]
    [InlineData(LaunchedProgram.DesktopApp, "DesktopApp", "AzurLaneModManager - Desktop.exe")]
    public void AProgramInItsReleaseFindsTheReleaseDirectory(LaunchedProgram program, string programDirectoryName, string launcherFileName)
    {
        string programDirectory = CreateRelease(programDirectoryName, launcherFileName);

        string? releaseDirectory = new ReleaseDirectoryLocator().Find(programDirectory, program);

        Assert.Equal(Path.GetFullPath(_directory.Path), releaseDirectory);
    }

    // A trailing separator, as AppContext.BaseDirectory has.
    [Fact]
    public void AProgramDirectoryWithATrailingSeparatorFindsTheReleaseDirectory()
    {
        string programDirectory = CreateRelease("Api", "AzurLaneModManager - Api.exe");

        string? releaseDirectory = new ReleaseDirectoryLocator().Find(programDirectory + Path.DirectorySeparatorChar, LaunchedProgram.ModServer);

        Assert.Equal(Path.GetFullPath(_directory.Path), releaseDirectory);
    }

    // A build from the source code, or a program moved out of its release: it has no launcher to update it.
    [Fact]
    public void WithoutItsLauncherAProgramHasNoRelease()
    {
        string programDirectory = CreateRelease("Api", "AzurLaneModManager - Desktop.exe");

        Assert.Null(new ReleaseDirectoryLocator().Find(programDirectory, LaunchedProgram.ModServer));
    }

    [Fact]
    public void AProgramInADirectoryWithAnotherNameHasNoRelease()
    {
        string programDirectory = CreateRelease("bin", "AzurLaneModManager - Api.exe");

        Assert.Null(new ReleaseDirectoryLocator().Find(programDirectory, LaunchedProgram.ModServer));
    }

    public void Dispose() =>
        _directory.Dispose();

    private string CreateRelease(string programDirectoryName, string launcherFileName)
    {
        string programDirectory = Path.Combine(_directory.Path, programDirectoryName);
        Directory.CreateDirectory(programDirectory);
        File.WriteAllText(Path.Combine(_directory.Path, launcherFileName), "launcher");

        return programDirectory;
    }
}
