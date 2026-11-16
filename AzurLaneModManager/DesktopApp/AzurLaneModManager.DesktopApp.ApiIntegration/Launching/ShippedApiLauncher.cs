using System.ComponentModel;
using System.Diagnostics;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Launching;

/// <summary>
/// Starts the Windows tray program that runs the Api.
/// As they are packed, it is in an "Api" directory: inside the desktop app's directory in a build, next to it in a release (Scripts/publish-release.cs).
/// Once it is moved from there, the user manages the Api themselves.
/// </summary>
public sealed class ShippedApiLauncher : IShippedApiLauncher
{
    private const string DirectoryName = "Api";
    private const string ProgramFileName = "AzurLaneModManager.Api.Tray.exe";

    /// <summary>
    /// Where the tray program is as it was packed, whether it is there or not: where it was found when the launcher was created, or else where a build has it.
    /// </summary>
    public string ProgramPath { get; }

    /// <summary>
    /// Whether the tray program is where it was packed.
    /// </summary>
    public bool IsShipped => File.Exists(ProgramPath);

    /// <param name="appDirectory">The directory of the desktop app's program.</param>
    public ShippedApiLauncher(string appDirectory)
    {
        string fullAppDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(appDirectory));
        string buildProgramPath = Path.Combine(fullAppDirectory, DirectoryName, ProgramFileName);
        string? parentDirectory = Path.GetDirectoryName(fullAppDirectory);
        string? releaseProgramPath = parentDirectory is null ? null : Path.Combine(parentDirectory, DirectoryName, ProgramFileName);

        ProgramPath = !File.Exists(buildProgramPath) && releaseProgramPath is not null && File.Exists(releaseProgramPath) ? releaseProgramPath : buildProgramPath;
    }

    public bool TryStart()
    {
        if (!IsShipped)
            return false;

        // A process of its own, which keeps running when the desktop app closes: the Api is independent of the app.
        ProcessStartInfo startInfo = new ProcessStartInfo(ProgramPath)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(ProgramPath)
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
}
