using System.ComponentModel;
using System.Diagnostics;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Launching;

/// <summary>
/// Starts the Windows tray program that runs the Api.
/// As they are packed, it is in the "Api" directory next to the desktop app's program; once it is moved from there, the user manages the Api themselves.
/// </summary>
public sealed class ShippedApiLauncher : IShippedApiLauncher
{
    private const string DirectoryName = "Api";
    private const string ProgramFileName = "AzurLaneModManager.Api.Tray.exe";

    /// <summary>
    /// Where the tray program is as it was packed, whether it is there or not.
    /// </summary>
    public string ProgramPath { get; }

    /// <summary>
    /// Whether the tray program is where it was packed.
    /// </summary>
    public bool IsShipped => File.Exists(ProgramPath);

    /// <param name="appDirectory">The directory of the desktop app's program.</param>
    public ShippedApiLauncher(string appDirectory)
    {
        ProgramPath = Path.Combine(appDirectory, DirectoryName, ProgramFileName);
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
