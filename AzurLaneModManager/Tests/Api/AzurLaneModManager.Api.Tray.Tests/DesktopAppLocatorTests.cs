using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tray.Tests;

public sealed class DesktopAppLocatorTests : IDisposable
{
    private const string TrayDirectoryName = "Api";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly DesktopAppLocator _locator = new DesktopAppLocator();
    private readonly string _trayDirectory;

    public DesktopAppLocatorTests()
    {
        _trayDirectory = Path.Combine(_directory.Path, TrayDirectoryName);
        Directory.CreateDirectory(_trayDirectory);
    }

    // As a build has it.
    [Fact]
    public void TheDesktopAppOneDirectoryUpIsFound()
    {
        string programPath = CreateDesktopAppProgram(_directory.Path);

        Assert.Equal(programPath, _locator.Find(_trayDirectory));
    }

    // As a release has it.
    [Fact]
    public void TheDesktopAppInTheDesktopAppDirectoryNextToTheTrayDirectoryIsFound()
    {
        string programPath = CreateDesktopAppProgram(Path.Combine(_directory.Path, "DesktopApp"));

        Assert.Equal(programPath, _locator.Find(_trayDirectory));
    }

    [Fact]
    public void ATrailingSeparatorOnTheTrayDirectoryMakesNoDifference()
    {
        string programPath = CreateDesktopAppProgram(_directory.Path);

        Assert.Equal(programPath, _locator.Find(_trayDirectory + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void NoDesktopAppIsNotFound() =>
        Assert.Null(_locator.Find(_trayDirectory));

    [Fact]
    public void ADesktopAppInTheTrayDirectoryItselfIsNotFound()
    {
        CreateDesktopAppProgram(_trayDirectory);

        Assert.Null(_locator.Find(_trayDirectory));
    }

    [Fact]
    public void ADesktopAppInAnotherDirectoryNextToTheTrayDirectoryIsNotFound()
    {
        CreateDesktopAppProgram(Path.Combine(_directory.Path, "Elsewhere"));

        Assert.Null(_locator.Find(_trayDirectory));
    }

    public void Dispose() =>
        _directory.Dispose();

    private static string CreateDesktopAppProgram(string directory)
    {
        Directory.CreateDirectory(directory);
        string programPath = Path.Combine(directory, DesktopAppLocator.ProgramFileName);
        File.WriteAllText(programPath, "");

        return programPath;
    }
}
