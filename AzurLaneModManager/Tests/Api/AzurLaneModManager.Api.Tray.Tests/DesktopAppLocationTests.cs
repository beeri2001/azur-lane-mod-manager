using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tray.Tests;

public sealed class DesktopAppLocationTests : IDisposable
{
    private const string TrayDirectoryName = "Api";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly string _trayDirectory;

    public DesktopAppLocationTests()
    {
        _trayDirectory = Path.Combine(_directory.Path, TrayDirectoryName);
        Directory.CreateDirectory(_trayDirectory);
    }

    [Fact]
    public void TheDesktopAppOneDirectoryUpIsFound()
    {
        string programPath = CreateDesktopAppProgram();

        Assert.Equal(programPath, DesktopAppLocation.Find(_trayDirectory));
    }

    [Fact]
    public void ATrailingSeparatorOnTheTrayDirectoryMakesNoDifference()
    {
        string programPath = CreateDesktopAppProgram();

        Assert.Equal(programPath, DesktopAppLocation.Find(_trayDirectory + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void NoDesktopAppOneDirectoryUpIsNotFound() =>
        Assert.Null(DesktopAppLocation.Find(_trayDirectory));

    [Fact]
    public void ADesktopAppInTheTrayDirectoryItselfIsNotFound()
    {
        File.WriteAllText(Path.Combine(_trayDirectory, DesktopAppLocation.ProgramFileName), "");

        Assert.Null(DesktopAppLocation.Find(_trayDirectory));
    }

    public void Dispose() =>
        _directory.Dispose();

    private string CreateDesktopAppProgram()
    {
        string programPath = Path.Combine(_directory.Path, DesktopAppLocation.ProgramFileName);
        File.WriteAllText(programPath, "");

        return programPath;
    }
}
