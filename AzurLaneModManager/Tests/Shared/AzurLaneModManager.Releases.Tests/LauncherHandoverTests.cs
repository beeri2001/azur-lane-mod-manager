using System.Diagnostics;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Releases.Tests;

public sealed class LauncherHandoverTests : IDisposable
{
    private const string StartedByLauncher = "1";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly LauncherHandover _handover = new LauncherHandover();

    [Theory]
    [InlineData(LaunchedProgram.ModServer, "Api", "AzurLaneModManager - Api.exe")]
    [InlineData(LaunchedProgram.DesktopApp, "DesktopApp", "AzurLaneModManager - Desktop.exe")]
    public void AProgramStartedDirectlyAfterACutOffSwapFindsItsLauncher(LaunchedProgram program, string programDirectoryName, string launcherFileName)
    {
        string programDirectory = CreateRelease(programDirectoryName, launcherFileName);
        CreateSwapJournal(programDirectoryName);

        string? launcherPath = _handover.FindSkippedLauncher(programDirectory, program, startedByLauncher: null);

        Assert.Equal(Path.Combine(Path.GetFullPath(_directory.Path), launcherFileName), launcherPath);
    }

    [Fact]
    public void WithoutACutOffSwapAProgramStartedDirectlyRunsItself()
    {
        string programDirectory = CreateRelease("DesktopApp", "AzurLaneModManager - Desktop.exe");

        Assert.Null(_handover.FindSkippedLauncher(programDirectory, LaunchedProgram.DesktopApp, startedByLauncher: null));
    }

    // An update that is unpacked but not applied yet has no journal: only the user's "Update" applies it.
    [Fact]
    public void AnUnpackedUpdateIsNoReasonToHandOver()
    {
        string programDirectory = CreateRelease("DesktopApp", "AzurLaneModManager - Desktop.exe");
        Directory.CreateDirectory(Path.Combine(_directory.Path, "Update", "DesktopApp", "DesktopApp"));

        Assert.Null(_handover.FindSkippedLauncher(programDirectory, LaunchedProgram.DesktopApp, startedByLauncher: null));
    }

    // The journal can still be there when the launcher could not delete it: handing over again would never end.
    [Fact]
    public void AProgramItsLauncherStartedNeverHandsOverAgain()
    {
        string programDirectory = CreateRelease("DesktopApp", "AzurLaneModManager - Desktop.exe");
        CreateSwapJournal("DesktopApp");

        Assert.Null(_handover.FindSkippedLauncher(programDirectory, LaunchedProgram.DesktopApp, StartedByLauncher));
    }

    [Fact]
    public void TheOtherProgramsCutOffSwapIsNoReasonToHandOver()
    {
        string programDirectory = CreateRelease("DesktopApp", "AzurLaneModManager - Desktop.exe");
        CreateSwapJournal("Api");

        Assert.Null(_handover.FindSkippedLauncher(programDirectory, LaunchedProgram.DesktopApp, startedByLauncher: null));
    }

    [Fact]
    public void WithoutItsLauncherAProgramRunsItself()
    {
        string programDirectory = CreateRelease("DesktopApp", "AzurLaneModManager - Api.exe");
        CreateSwapJournal("DesktopApp");

        Assert.Null(_handover.FindSkippedLauncher(programDirectory, LaunchedProgram.DesktopApp, startedByLauncher: null));
    }

    [Fact]
    public void TheLauncherWaitsForThisProgramAndGetsItsArguments()
    {
        string launcherPath = Path.Combine(_directory.Path, "AzurLaneModManager - Api.exe");

        ProcessStartInfo startInfo = _handover.CreateStartInfo(launcherPath, ["--urls=http://localhost:1", "--Storage:DataDirectory=a b"]);

        Assert.Equal(launcherPath, startInfo.FileName);
        Assert.Equal([$"--wait-for-process={Environment.ProcessId}", "--urls=http://localhost:1", "--Storage:DataDirectory=a b"], startInfo.ArgumentList);
    }

    // Windows refuses to move a directory that is a process's current one, and the launcher may have to move the program's.
    [Fact]
    public void TheLauncherDoesNotStartInTheProgramsDirectory()
    {
        ProcessStartInfo startInfo = _handover.CreateStartInfo(Path.Combine(_directory.Path, "AzurLaneModManager - Api.exe"), []);

        Assert.Equal(_directory.Path, startInfo.WorkingDirectory);
    }

    [Fact]
    public void WhenTheLauncherCannotBeStartedTheProgramIsToldSo()
    {
        string programDirectory = CreateRelease("DesktopApp", "AzurLaneModManager - Desktop.exe");
        CreateSwapJournal("DesktopApp");

        // The launcher in this release is a text file, which no system starts.
        Assert.False(_handover.TryHandOver(programDirectory, LaunchedProgram.DesktopApp, startedByLauncher: null, []));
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

    private void CreateSwapJournal(string programDirectoryName)
    {
        string updateDirectory = Path.Combine(_directory.Path, "Update", programDirectoryName);
        Directory.CreateDirectory(updateDirectory);
        File.WriteAllText(Path.Combine(updateDirectory, "swap-journal.txt"), "swapping");
    }
}
