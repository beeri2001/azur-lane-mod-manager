using AzurLaneModManager.Releases;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Launcher.Tests;

public sealed class LaunchedProgramLocatorTests : IDisposable
{
    private const string DesktopAppRelativePath = @"DesktopApp\AzurLaneModManager.DesktopApp.exe";
    private const string ModServerRelativePath = @"Api\AzurLaneModManager.Api.Tray.exe";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly LaunchedProgramLocator _locator = new LaunchedProgramLocator();

    [Fact]
    public void TheDesktopAppInTheDesktopAppDirectoryIsFound()
    {
        string programPath = CreateProgram(DesktopAppRelativePath);

        Assert.Equal(programPath, _locator.Find(_directory.Path, LaunchedProgram.DesktopApp));
    }

    [Fact]
    public void TheModServersTrayProgramInTheApiDirectoryIsFound()
    {
        string programPath = CreateProgram(ModServerRelativePath);

        Assert.Equal(programPath, _locator.Find(_directory.Path, LaunchedProgram.ModServer));
    }

    [Fact]
    public void ATrailingSeparatorOnTheLauncherDirectoryMakesNoDifference()
    {
        string programPath = CreateProgram(DesktopAppRelativePath);

        Assert.Equal(programPath, _locator.Find(_directory.Path + Path.DirectorySeparatorChar, LaunchedProgram.DesktopApp));
    }

    [Fact]
    public void AMissingProgramIsNotFound() =>
        Assert.Null(_locator.Find(_directory.Path, LaunchedProgram.DesktopApp));

    [Fact]
    public void TheOtherLaunchersProgramIsNotFound()
    {
        CreateProgram(ModServerRelativePath);

        Assert.Null(_locator.Find(_directory.Path, LaunchedProgram.DesktopApp));
    }

    [Fact]
    public void AProgramDirectlyInTheLauncherDirectoryIsNotFound()
    {
        CreateProgram(Path.GetFileName(DesktopAppRelativePath));

        Assert.Null(_locator.Find(_directory.Path, LaunchedProgram.DesktopApp));
    }

    public void Dispose() =>
        _directory.Dispose();

    private string CreateProgram(string relativePath)
    {
        string programPath = Path.Combine(_directory.Path, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(programPath)!);
        File.WriteAllBytes(programPath, []);

        return programPath;
    }
}
