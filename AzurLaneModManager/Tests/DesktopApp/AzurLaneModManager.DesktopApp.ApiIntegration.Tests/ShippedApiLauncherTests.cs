using AzurLaneModManager.DesktopApp.ApiIntegration.Launching;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class ShippedApiLauncherTests : IDisposable
{
    private const string TrayProgramFileName = "AzurLaneModManager.Api.Tray.exe";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly string _appDirectory;

    public ShippedApiLauncherTests()
    {
        _appDirectory = Path.Combine(_directory.Path, "DesktopApp");
        Directory.CreateDirectory(_appDirectory);
    }

    // As a build has it.
    [Fact]
    public void TheApiInTheApiDirectoryInsideTheAppsDirectoryIsShipped()
    {
        string programPath = CreateTrayProgram(_appDirectory);

        ShippedApiLauncher launcher = new ShippedApiLauncher(_appDirectory);

        Assert.True(launcher.IsShipped);
        Assert.Equal(programPath, launcher.ProgramPath);
    }

    // As a release has it.
    [Fact]
    public void TheApiInTheApiDirectoryNextToTheAppsDirectoryIsShipped()
    {
        string programPath = CreateTrayProgram(_directory.Path);

        ShippedApiLauncher launcher = new ShippedApiLauncher(_appDirectory + Path.DirectorySeparatorChar);

        Assert.True(launcher.IsShipped);
        Assert.Equal(programPath, launcher.ProgramPath);
    }

    [Fact]
    public void WithoutAnApiTheProgramPathIsWhereABuildHasIt()
    {
        ShippedApiLauncher launcher = new ShippedApiLauncher(_appDirectory);

        Assert.False(launcher.IsShipped);
        Assert.Equal(Path.Combine(_appDirectory, "Api", TrayProgramFileName), launcher.ProgramPath);
    }

    [Fact]
    public void DoesNotStartAnythingWhenTheApiIsNotNextToTheApp()
    {
        ShippedApiLauncher launcher = new ShippedApiLauncher(_appDirectory);

        Assert.False(launcher.TryStart());
    }

    public void Dispose() =>
        _directory.Dispose();

    private static string CreateTrayProgram(string parentDirectory)
    {
        string apiDirectory = Path.Combine(parentDirectory, "Api");
        Directory.CreateDirectory(apiDirectory);
        string programPath = Path.Combine(apiDirectory, TrayProgramFileName);
        File.WriteAllText(programPath, "");

        return programPath;
    }
}
