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

    [Fact]
    public void ABuildStartsTheTrayProgramItself()
    {
        string programPath = CreateTrayProgram(_appDirectory);

        ShippedApiLauncher launcher = new ShippedApiLauncher(_appDirectory);

        Assert.Equal(programPath, launcher.StartPath);
    }

    [Fact]
    public void AReleaseStartsTheTrayProgramThroughItsLauncher()
    {
        CreateTrayProgram(_directory.Path);
        string launcherPath = CreateLauncher();

        ShippedApiLauncher launcher = new ShippedApiLauncher(_appDirectory);

        Assert.Equal(launcherPath, launcher.StartPath);
    }

    // The launcher waits for the swap of the mod server's directory to end, so the app need not find the program itself.
    [Fact]
    public void WhileTheApiDirectoryIsBeingSwappedTheLauncherStillStartsIt()
    {
        string launcherPath = CreateLauncher();

        ShippedApiLauncher launcher = new ShippedApiLauncher(_appDirectory);

        Assert.True(launcher.IsShipped);
        Assert.Equal(launcherPath, launcher.StartPath);
    }

    public void Dispose() =>
        _directory.Dispose();

    private string CreateLauncher()
    {
        string launcherPath = Path.Combine(_directory.Path, "AzurLaneModManager - Api.exe");
        File.WriteAllText(launcherPath, "");

        return launcherPath;
    }

    private static string CreateTrayProgram(string parentDirectory)
    {
        string apiDirectory = Path.Combine(parentDirectory, "Api");
        Directory.CreateDirectory(apiDirectory);
        string programPath = Path.Combine(apiDirectory, TrayProgramFileName);
        File.WriteAllText(programPath, "");

        return programPath;
    }
}
