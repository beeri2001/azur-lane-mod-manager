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

    [Fact]
    public void TheDesktopAppOneDirectoryUpIsFound()
    {
        string programPath = CreateDesktopAppProgram();

        Assert.Equal(programPath, _locator.Find(_trayDirectory));
    }

    [Fact]
    public void ATrailingSeparatorOnTheTrayDirectoryMakesNoDifference()
    {
        string programPath = CreateDesktopAppProgram();

        Assert.Equal(programPath, _locator.Find(_trayDirectory + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void NoDesktopAppOneDirectoryUpIsNotFound() =>
        Assert.Null(_locator.Find(_trayDirectory));

    [Fact]
    public void ADesktopAppInTheTrayDirectoryItselfIsNotFound()
    {
        File.WriteAllText(Path.Combine(_trayDirectory, DesktopAppLocator.ProgramFileName), "");

        Assert.Null(_locator.Find(_trayDirectory));
    }

    public void Dispose() =>
        _directory.Dispose();

    private string CreateDesktopAppProgram()
    {
        string programPath = Path.Combine(_directory.Path, DesktopAppLocator.ProgramFileName);
        File.WriteAllText(programPath, "");

        return programPath;
    }
}
