using AzurLaneModManager.Releases;

namespace AzurLaneModManager.DesktopApp.WinUI;

/// <summary>
/// Starts the desktop app, unless it was started without its launcher while a swap was cut off: then the launcher finishes the swap first and starts it again.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Before anything reads the settings: a swap that was cut off can have left the app without the user's.
        string? startedByLauncher = Environment.GetEnvironmentVariable(LauncherHandover.StartedByLauncherVariable);
        if (new LauncherHandover().TryHandOver(AppContext.BaseDirectory, LaunchedProgram.DesktopApp, startedByLauncher, args))
            return;

        XamlGeneratedProgram.XamlGeneratedMain();
    }
}
