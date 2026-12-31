using System.ComponentModel;
using System.Diagnostics;

namespace AzurLaneModManager.Releases;

/// <summary>
/// Lets a Windows program that was started directly, without its launcher, hand over to it when a swap was cut off: only the launcher finishes or undoes one.
/// Without a cut off swap the program just runs.
/// </summary>
public sealed class LauncherHandover
{
    /// <summary>
    /// The environment variable a launcher sets for the program it starts.
    /// That program never hands over: a swap journal the launcher could not delete would make the two start each other without end.
    /// </summary>
    public const string StartedByLauncherVariable = "AZURLANEMODMANAGER_STARTED_BY_LAUNCHER";

    /// <summary>
    /// Starts the launcher of <paramref name="program"/> when a swap was cut off and the launcher was skipped (<see cref="FindSkippedLauncher"/>).
    /// </summary>
    /// <param name="programDirectory">The directory the program runs from.</param>
    /// <param name="program">The program that is starting.</param>
    /// <param name="startedByLauncher">The value of <see cref="StartedByLauncherVariable"/>.</param>
    /// <param name="arguments">The program's own arguments, which it gets again from the launcher.</param>
    /// <returns>Whether the launcher was started, so this program has to end; otherwise it goes on starting.</returns>
    public bool TryHandOver(string programDirectory, LaunchedProgram program, string? startedByLauncher, IReadOnlyList<string> arguments)
    {
        string? launcherPath = FindSkippedLauncher(programDirectory, program, startedByLauncher);
        if (launcherPath is null)
            return false;

        try
        {
            using Process? launcher = Process.Start(CreateStartInfo(launcherPath, arguments));

            return launcher is not null;
        }
        catch (Win32Exception)
        {
            // Windows refused to start it (blocked, for example): the program itself may still run.
            return false;
        }
    }

    /// <summary>
    /// The launcher of <paramref name="program"/> running from <paramref name="programDirectory"/>, when a swap of it was cut off and the launcher did not start it.
    /// Null when the launcher did (<paramref name="startedByLauncher"/>, the value of <see cref="StartedByLauncherVariable"/>, is not empty), there is no such swap,
    ///  or the program does not run from a release.
    /// </summary>
    public string? FindSkippedLauncher(string programDirectory, LaunchedProgram program, string? startedByLauncher)
    {
        if (!string.IsNullOrEmpty(startedByLauncher))
            return null;

        string? releaseDirectory = new ReleaseDirectoryLocator().Find(programDirectory, program);
        if (releaseDirectory is null)
            return null;

        string journalPath = Path.Combine(releaseDirectory, ReleaseLayout.UpdateDirectoryName, ReleaseLayout.ProgramDirectoryNames[program], ReleaseLayout.SwapJournalFileName);

        return File.Exists(journalPath) ? Path.Combine(releaseDirectory, ReleaseLayout.LauncherFileNames[program]) : null;
    }

    /// <summary>
    /// How the launcher at <paramref name="launcherPath"/> is started: it waits for this program to end, and then starts it again with <paramref name="arguments"/>.
    /// </summary>
    public ProcessStartInfo CreateStartInfo(string launcherPath, IReadOnlyList<string> arguments)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo(launcherPath)
        {
            UseShellExecute = false,
            // Not this program's own directory, which the launcher may have to move.
            WorkingDirectory = Path.GetDirectoryName(launcherPath)!
        };
        startInfo.ArgumentList.Add($"{LauncherArguments.WaitForProcessPrefix}{Environment.ProcessId}");
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        return startInfo;
    }
}
