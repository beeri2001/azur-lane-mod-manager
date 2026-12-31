using System.Diagnostics;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.Launcher.Tests;

public sealed class LaunchedProgramStarterTests
{
    private const string ProgramPath = @"C:\Release\DesktopApp\AzurLaneModManager.DesktopApp.exe";

    // Without it, a program that still finds a swap journal would start its launcher again, without end.
    [Fact]
    public void TheProgramIsToldThatItsLauncherStartedIt()
    {
        ProcessStartInfo startInfo = new LaunchedProgramStarter().CreateStartInfo(ProgramPath, []);

        Assert.False(string.IsNullOrEmpty(startInfo.Environment[LauncherHandover.StartedByLauncherVariable]));
    }

    [Fact]
    public void TheProgramStartsInItsOwnDirectoryWithTheArguments()
    {
        ProcessStartInfo startInfo = new LaunchedProgramStarter().CreateStartInfo(ProgramPath, ["--first=1", "--second=a b"]);

        Assert.Equal(ProgramPath, startInfo.FileName);
        Assert.Equal(@"C:\Release\DesktopApp", startInfo.WorkingDirectory);
        Assert.Equal(["--first=1", "--second=a b"], startInfo.ArgumentList);
    }
}
