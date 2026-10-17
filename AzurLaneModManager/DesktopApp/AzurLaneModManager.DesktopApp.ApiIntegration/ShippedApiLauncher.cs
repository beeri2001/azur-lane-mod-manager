using System.ComponentModel;
using System.Diagnostics;

namespace AzurLaneModManager.DesktopApp.ApiIntegration;

/// <summary>
/// Starts the Windows tray program that runs the Api. As they are packed, it is in the "Api" directory next to the
/// desktop app's program; once it is moved from there, the user manages the Api themselves.
/// </summary>
public sealed class ShippedApiLauncher : IShippedApiLauncher
{
    private const string DirectoryName = "Api";
    private const string ProgramFileName = "AzurLaneModManager.Api.Tray.exe";

    private readonly string _programPath;

    /// <param name="appDirectory">The directory of the desktop app's program.</param>
    public ShippedApiLauncher(string appDirectory)
    {
        _programPath = Path.Combine(appDirectory, DirectoryName, ProgramFileName);
    }

    public bool TryStart()
    {
        if (!File.Exists(_programPath))
            return false;

        // A process of its own, which keeps running when the desktop app closes: the Api is independent of the app.
        ProcessStartInfo startInfo = new ProcessStartInfo(_programPath)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(_programPath)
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
