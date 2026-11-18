using System.ComponentModel;
using System.Diagnostics;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Launching;

/// <summary>
/// Starts the Windows tray program that runs the Api.
/// As they are packed, it is in an "Api" directory: inside the desktop app's directory in a build, next to it in a release (Scripts/publish-release.cs).
/// In a release it is started through its launcher, which first waits for or finishes a swap of its directory.
/// Once it is moved from there, the user manages the Api themselves.
/// </summary>
public sealed class ShippedApiLauncher : IShippedApiLauncher
{
    private readonly ReleaseDirectoryLocator _releaseDirectoryLocator = new ReleaseDirectoryLocator();

    /// <summary>
    /// Where the tray program is as it was packed, whether it is there or not: where it was found when the launcher was created, or else where a build has it.
    /// </summary>
    public string ProgramPath { get; }

    /// <summary>
    /// What starts the tray program: its launcher in a release, and otherwise the program itself.
    /// </summary>
    public string StartPath =>
        _releaseDirectoryLocator.FindStartPath(ProgramPath, LaunchedProgram.ModServer);

    /// <summary>
    /// Whether the tray program can be started from where it was packed.
    /// </summary>
    public bool IsShipped => File.Exists(StartPath);

    /// <param name="appDirectory">The directory of the desktop app's program.</param>
    public ShippedApiLauncher(string appDirectory)
    {
        string directoryName = ReleaseLayout.ProgramDirectoryNames[LaunchedProgram.ModServer];
        string programFileName = ReleaseLayout.ProgramFileNames[LaunchedProgram.ModServer];
        string fullAppDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(appDirectory));
        string buildProgramPath = Path.Combine(fullAppDirectory, directoryName, programFileName);
        string? parentDirectory = Path.GetDirectoryName(fullAppDirectory);

        ProgramPath = parentDirectory is not null && !File.Exists(buildProgramPath) && IsInRelease(parentDirectory, directoryName, programFileName)
            ? Path.Combine(parentDirectory, directoryName, programFileName)
            : buildProgramPath;
    }

    public bool TryStart()
    {
        if (!IsShipped)
            return false;

        string startPath = StartPath;
        // A process of its own, which keeps running when the desktop app closes: the Api is independent of the app.
        ProcessStartInfo startInfo = new ProcessStartInfo(startPath)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(startPath)
        };

        try
        {
            using Process? process = Process.Start(startInfo);

            return process is not null;
        }
        catch (Win32Exception)
        {
            // Windows refused to start it (blocked, or not a program it can run).
            return false;
        }
    }

    // The launcher counts too: while the mod server's directory is being swapped, the program is briefly not there.
    private static bool IsInRelease(string releaseDirectory, string directoryName, string programFileName) =>
        File.Exists(Path.Combine(releaseDirectory, directoryName, programFileName))
        || File.Exists(Path.Combine(releaseDirectory, ReleaseLayout.LauncherFileNames[LaunchedProgram.ModServer]));
}
