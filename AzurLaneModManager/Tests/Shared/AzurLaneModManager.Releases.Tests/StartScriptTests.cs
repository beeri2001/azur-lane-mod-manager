using System.Diagnostics;
using System.Globalization;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Releases.Tests;

// Runs the start script of a Linux release (Scripts/azurlanemodmanager-api.sh) in a release directory with stand-ins for the mod server.
// A stand-in writes a line for each start: its version, whether the script says it started it, and its arguments.
// It ends with the exit codes in its directory's "exit-codes" file, one for each start, and with 0 after the last one.
// An update in its directory's "next-update" is put where the mod server unpacks one.
public sealed class StartScriptTests : IDisposable
{
    private const string ScriptFileName = "azurlanemodmanager-api.sh";
    private const string ProgramFileName = "AzurLaneModManager.Api";
    private const string NextUpdateDirectoryName = "next-update";

    private const string StandIn = $$"""
        #!/bin/sh
        directory=$(dirname "$0")
        echo "$(cat "$directory/version") script=${{StartScript.StartedByScriptVariable}} arguments=$*"
        if [ -d "$directory/{{NextUpdateDirectoryName}}" ]; then
            mkdir "$directory/../Update"
            mv "$directory/{{NextUpdateDirectoryName}}" "$directory/../Update/Api"
        fi
        code=$(head -n 1 "$directory/exit-codes" 2>/dev/null)
        sed -i 1d "$directory/exit-codes" 2>/dev/null
        exit "${code:-0}"
        """;

    // Runs until it is asked to stop, as the mod server does.
    private const string WaitingStandIn = """
        #!/bin/sh
        trap 'echo stopped; exit 0' TERM
        echo running
        while :; do sleep 0.1; done
        """;

    private static readonly string UpdateRequested = StartScript.UpdateRequestedExitCode.ToString(CultureInfo.InvariantCulture);

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    private string CommandsDirectory => Path.Combine(_directory.Path, "commands");
    private string ReleaseDirectory => Path.Combine(_directory.Path, "a release");
    private string ScriptPath => Path.Combine(ReleaseDirectory, ScriptFileName);
    private string ProgramDirectory => Path.Combine(ReleaseDirectory, "Api");
    private string UpdateDirectory => Path.Combine(ReleaseDirectory, "Update", "Api");
    private string NewProgramDirectory => Path.Combine(UpdateDirectory, "Api");
    private string PreviousProgramDirectory => Path.Combine(UpdateDirectory, "Previous", "Api");
    private string JournalPath => Path.Combine(UpdateDirectory, ReleaseLayout.SwapJournalFileName);

    [Fact]
    public async Task TheModServerGetsTheArgumentsAndItsExitCodeIsPassedOn()
    {
        CreateRelease(exitCodes: "3");

        (int exitCode, IReadOnlyList<string> output) = await RunAsync("--Network:Port=36400", "--Name=two words");

        Assert.Equal(3, exitCode);
        Assert.Equal(["old script=1 arguments=--Network:Port=36400 --Name=two words"], output);
    }

    [Fact]
    public async Task ARequestedUpdateIsSwappedInAndStartedWithTheSameArguments()
    {
        CreateRelease(UpdateRequested);
        CreateUpdate();
        File.AppendAllText(Path.Combine(UpdateDirectory, ScriptFileName), "\n# the new version's script\n");

        (int exitCode, IReadOnlyList<string> output) = await RunAsync("--Network:Port=36400");

        Assert.Equal(0, exitCode);
        Assert.Equal(["old script=1 arguments=--Network:Port=36400", "new script=1 arguments=--Network:Port=36400"], output);
        AssertNewVersionIsInPlace();
        Assert.EndsWith("# the new version's script\n", File.ReadAllText(ScriptPath));
    }

    [Fact]
    public async Task TheUsersSettingsAreKept()
    {
        CreateRelease(UpdateRequested);
        CreateUpdate();
        File.WriteAllText(Path.Combine(ProgramDirectory, "appsettings.json"), "the user's settings");
        File.WriteAllText(Path.Combine(ProgramDirectory, "appsettings.Local.json"), "the user's local settings");

        await RunAsync();

        Assert.Equal("the user's settings", File.ReadAllText(Path.Combine(ProgramDirectory, "appsettings.json")));
        Assert.Equal("the user's local settings", File.ReadAllText(Path.Combine(ProgramDirectory, "appsettings.Local.json")));
    }

    // Two updates in a row, without the script being started again by hand.
    [Fact]
    public async Task AnUpdatedModServerCanUpdateAgain()
    {
        CreateRelease(UpdateRequested);
        CreateUpdate(UpdateRequested);
        string nextUpdateDirectory = Path.Combine(NewProgramDirectory, NextUpdateDirectoryName);
        WriteVersion(Path.Combine(nextUpdateDirectory, "Api"), "newest", []);
        File.Copy(ScriptPath, Path.Combine(nextUpdateDirectory, ScriptFileName));

        (int exitCode, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(["old script=1 arguments=", "new script=1 arguments=", "newest script=1 arguments="], output);
        AssertVersionIsInPlace("newest");
    }

    [Fact]
    public async Task WithoutAnUnpackedUpdateTheModServerIsStartedAgain()
    {
        CreateRelease(UpdateRequested);

        (int exitCode, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(["old script=1 arguments=", "old script=1 arguments="], output);
    }

    // An unpacking that was cut off leaves an update that is not whole, so one nobody asked for is never swapped in.
    [Fact]
    public async Task AnUpdateThatWasNotAskedForIsLeftAlone()
    {
        CreateRelease();
        CreateUpdate();

        (int _, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(["old script=1 arguments="], output);
        Assert.True(Directory.Exists(NewProgramDirectory));
    }

    // A power cut can come after any step.
    [Theory]
    [InlineData(CutOffAfter.JournalWritten)]
    [InlineData(CutOffAfter.OldVersionMovedAside)]
    [InlineData(CutOffAfter.NewVersionMovedIn)]
    public async Task ASwapThatWasCutOffIsFinishedAtTheNextStart(CutOffAfter cutOffAfter)
    {
        CreateRelease();
        CreateUpdate();
        File.WriteAllText(Path.Combine(ProgramDirectory, "appsettings.json"), "the user's settings");
        File.WriteAllText(JournalPath, "swapping");
        if (cutOffAfter >= CutOffAfter.OldVersionMovedAside)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PreviousProgramDirectory)!);
            Directory.Move(ProgramDirectory, PreviousProgramDirectory);
        }
        if (cutOffAfter >= CutOffAfter.NewVersionMovedIn)
            Directory.Move(NewProgramDirectory, ProgramDirectory);

        (int exitCode, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(["new script=1 arguments="], output);
        Assert.Equal("the user's settings", File.ReadAllText(Path.Combine(ProgramDirectory, "appsettings.json")));
        AssertNewVersionIsInPlace();
    }

    // Only the deleting was cut off: settings the user changed since then are not replaced with the old version's.
    [Fact]
    public async Task ASwapThatWasDoneIsOnlyCleanedUp()
    {
        CreateRelease();
        File.WriteAllText(Path.Combine(ProgramDirectory, "version"), "new");
        File.WriteAllText(Path.Combine(ProgramDirectory, "appsettings.json"), "changed after the update");
        Directory.CreateDirectory(PreviousProgramDirectory);
        File.WriteAllText(Path.Combine(PreviousProgramDirectory, "appsettings.json"), "the old settings");
        File.WriteAllText(JournalPath, "done");

        (int _, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(["new script=1 arguments="], output);
        Assert.Equal("changed after the update", File.ReadAllText(Path.Combine(ProgramDirectory, "appsettings.json")));
        AssertNewVersionIsInPlace();
    }

    // Settings that cannot be copied, over a directory with their name, stand for any step that fails.
    [Fact]
    public async Task ASwapThatFailsIsUndoneAndTheOldVersionStarts()
    {
        CreateRelease(UpdateRequested);
        CreateUpdate();
        string settingsPath = Path.Combine(ProgramDirectory, "appsettings.json");
        File.WriteAllText(settingsPath, "the user's settings");
        string newSettingsPath = Path.Combine(NewProgramDirectory, "appsettings.json");
        File.Delete(newSettingsPath);
        Directory.CreateDirectory(Path.Combine(newSettingsPath, "appsettings.json"));

        (int exitCode, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(["old script=1 arguments=", "old script=1 arguments="], output);
        Assert.Equal("the user's settings", File.ReadAllText(settingsPath));
        Assert.False(File.Exists(JournalPath));
    }

    // systemctl stop also ends the commands the script runs, and only the last writes to the disk are left once the swap is done.
    [Fact]
    public async Task AWriteToTheDiskThatIsStoppedDoesNotUndoTheSwap()
    {
        CreateRelease(UpdateRequested);
        CreateUpdate();
        WriteCommand("sync", "exit 1");

        (int exitCode, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(["old script=1 arguments=", "new script=1 arguments="], output);
        AssertNewVersionIsInPlace();
    }

    // The script starts over as the new version's, which knows nothing of a stop the old one was asked for.
    // The stop comes from chmod, which the script only uses before that.
    [Fact]
    public async Task AStopWhileAnUpdateIsStartedStartsNothingAndTheNextStartFinishesIt()
    {
        CreateRelease(UpdateRequested);
        CreateUpdate();
        string commandPath = WriteCommand("chmod", """
            kill -TERM "$PPID"
            exec /bin/chmod "$@"
            """);

        (int stoppedExitCode, IReadOnlyList<string> stoppedOutput) = await RunAsync();
        File.Delete(commandPath);
        (int exitCode, IReadOnlyList<string> output) = await RunAsync();

        Assert.Equal(0, stoppedExitCode);
        Assert.Equal(["old script=1 arguments="], stoppedOutput);
        Assert.Equal(0, exitCode);
        Assert.Equal(["new script=1 arguments="], output);
        AssertNewVersionIsInPlace();
    }

    // A systemd unit, or a link in the user's own programs directory.
    [Fact]
    public async Task TheScriptFindsItsReleaseThroughALinkAndFromAnotherDirectory()
    {
        CreateRelease();
        string linkPath = Path.Combine(_directory.Path, "mod-server");
        File.CreateSymbolicLink(linkPath, ScriptPath);

        (int exitCode, IReadOnlyList<string> output) = await RunScriptAsync(linkPath);

        Assert.Equal(0, exitCode);
        Assert.Equal(["old script=1 arguments="], output);
    }

    // systemctl stop and kill reach the script, which must not leave its mod server running or start it again.
    [Theory]
    [InlineData("TERM")]
    [InlineData("INT")]
    public async Task StoppingTheScriptStopsTheModServerFirst(string signal)
    {
        CreateRelease();
        WriteProgram(ProgramDirectory, WaitingStandIn);
        using Process script = StartProcess(ScriptPath);
        string? firstLine = await script.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken);

        using (Process kill = Process.Start("/bin/kill", ["-s", signal, script.Id.ToString()]))
            await kill.WaitForExitAsync(TestContext.Current.CancellationToken);
        string rest = await script.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await script.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal("running", firstLine);
        Assert.Equal("stopped\n", rest);
        Assert.Equal(0, script.ExitCode);
    }

    public void Dispose() =>
        _directory.Dispose();

    // The steps of a swap, in their order.
    public enum CutOffAfter
    {
        #region Steps

        JournalWritten = 10,
        OldVersionMovedAside = 11,
        NewVersionMovedIn = 12

        #endregion
    }

    private static void SkipOnWindows() =>
        Assert.SkipUnless(!OperatingSystem.IsWindows(), "The start script is for Linux.");

    private static void WriteExecutable(string path, string content)
    {
        File.WriteAllText(path, content.ReplaceLineEndings("\n") + "\n");
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    private static void WriteProgram(string programDirectory, string content) =>
        WriteExecutable(Path.Combine(programDirectory, ProgramFileName), content);

    private static void WriteVersion(string programDirectory, string version, string[] exitCodes)
    {
        Directory.CreateDirectory(programDirectory);
        WriteProgram(programDirectory, StandIn);
        File.WriteAllText(Path.Combine(programDirectory, "version"), version);
        File.WriteAllText(Path.Combine(programDirectory, "appsettings.json"), $"the {version} version's settings");
        File.WriteAllLines(Path.Combine(programDirectory, "exit-codes"), exitCodes);
    }

    // The commands a test wrote with WriteCommand come before the system's own.
    private Process StartProcess(string scriptPath, params string[] arguments)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, WorkingDirectory = Path.GetTempPath() };
        startInfo.Environment["PATH"] = $"{CommandsDirectory}:{Environment.GetEnvironmentVariable("PATH")}";
        startInfo.ArgumentList.Add(scriptPath);
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        return Process.Start(startInfo)!;
    }

    private async Task<(int ExitCode, IReadOnlyList<string> Output)> RunScriptAsync(string scriptPath, params string[] arguments)
    {
        using Process script = StartProcess(scriptPath, arguments);
        string output = await script.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await script.WaitForExitAsync(TestContext.Current.CancellationToken);

        return (script.ExitCode, output.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    private Task<(int ExitCode, IReadOnlyList<string> Output)> RunAsync(params string[] arguments) =>
        RunScriptAsync(ScriptPath, arguments);

    private void CreateRelease(params string[] exitCodes)
    {
        SkipOnWindows();
        WriteVersion(ProgramDirectory, "old", exitCodes);
        File.Copy(Path.Combine(AppContext.BaseDirectory, ScriptFileName), ScriptPath);
    }

    private void CreateUpdate(params string[] exitCodes)
    {
        WriteVersion(NewProgramDirectory, "new", exitCodes);
        File.Copy(ScriptPath, Path.Combine(UpdateDirectory, ScriptFileName));
    }

    // Runs in place of the system's command with that name.
    private string WriteCommand(string name, string content)
    {
        string path = Path.Combine(CommandsDirectory, name);
        Directory.CreateDirectory(CommandsDirectory);
        WriteExecutable(path, "#!/bin/sh\n" + content);

        return path;
    }

    private void AssertNewVersionIsInPlace() =>
        AssertVersionIsInPlace("new");

    private void AssertVersionIsInPlace(string version)
    {
        Assert.Equal(version, File.ReadAllText(Path.Combine(ProgramDirectory, "version")));
        Assert.False(Directory.Exists(Path.Combine(ReleaseDirectory, "Update")));
    }
}
