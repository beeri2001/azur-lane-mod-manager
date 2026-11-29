using System.ComponentModel;
using System.Diagnostics;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// Starts the launcher of the desktop app's unpacked update, as a process of its own that outlives this program.
/// </summary>
public sealed class DesktopUpdateLauncher : IDesktopUpdateLauncher
{
    public bool TryStart(string releaseDirectory)
    {
        try
        {
            using Process? launcher = Process.Start(CreateStartInfo(releaseDirectory));

            return launcher is not null;
        }
        catch (Win32Exception)
        {
            // Windows refused to start it (blocked, or the file is gone).
            return false;
        }
    }

    /// <summary>
    /// How the launcher in the update directory of <paramref name="releaseDirectory"/> is started: it waits for this program to end, and then applies the update.
    /// </summary>
    public ProcessStartInfo CreateStartInfo(string releaseDirectory)
    {
        string updateDirectory = Path.Combine(releaseDirectory, ReleaseLayout.UpdateDirectoryName, ReleaseLayout.ProgramDirectoryNames[LaunchedProgram.DesktopApp]);
        ProcessStartInfo startInfo = new ProcessStartInfo(Path.Combine(updateDirectory, ReleaseLayout.LauncherFileNames[LaunchedProgram.DesktopApp]))
        {
            UseShellExecute = false,
            // Not this program's own directory, which the launcher is about to move.
            WorkingDirectory = releaseDirectory
        };
        startInfo.ArgumentList.Add(LauncherArguments.ApplyUpdate);
        startInfo.ArgumentList.Add($"{LauncherArguments.WaitForProcessPrefix}{Environment.ProcessId}");

        return startInfo;
    }
}
