using AzurLaneModManager.Releases;
using AzurLaneModManager.WindowsStartup;

namespace AzurLaneModManager.Api.Tray;

/// <summary>
/// Starts the tray program, unless one already runs in this Windows session.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using SingleInstanceGate? gate = SingleInstanceGate.Factory.TryEnter(SingleInstanceGate.TrayProgramName);
        if (gate is null)
            return;

        // Before anything reads the settings: a swap that was cut off can have left this program without the user's.
        string? startedByLauncher = Environment.GetEnvironmentVariable(LauncherHandover.StartedByLauncherVariable);
        if (new LauncherHandover().TryHandOver(AppContext.BaseDirectory, LaunchedProgram.ModServer, startedByLauncher, args))
            return;

        ApplicationConfiguration.Initialize();

        // Only "--key=value" settings, as the Api's own program takes them.
        IEnumerable<string> query =
            from argument in args
            where argument.StartsWith("--")
            select argument;

        string[] settingArguments = query.ToArray();
        string programPath = Environment.ProcessPath
            ?? throw new InvalidOperationException("The tray program's own path is not known.");
        ReleaseDirectoryLocator releaseDirectoryLocator = new ReleaseDirectoryLocator();
        // The same entry the desktop app's setting switches.
        string startPath = releaseDirectoryLocator.FindStartPath(programPath, LaunchedProgram.ModServer);
        WindowsStartupEntry startupEntry = new WindowsStartupEntry(WindowsStartupEntry.RunKeyPath, WindowsStartupEntry.TrayProgramValueName, startPath);
        string? desktopAppPath = new DesktopAppLocator().Find(AppContext.BaseDirectory);
        string? desktopAppStartPath = desktopAppPath is null ? null : releaseDirectoryLocator.FindStartPath(desktopAppPath, LaunchedProgram.DesktopApp);
        string? releaseDirectory = releaseDirectoryLocator.Find(AppContext.BaseDirectory, LaunchedProgram.ModServer);
        ReleaseZipUnpacker unpacker = new ReleaseZipUnpacker(ReleaseZipUnpacker.MaximumReleaseSize);

        using TrayApplicationContext context = new TrayApplicationContext(settingArguments, startupEntry, desktopAppStartPath, releaseDirectory, unpacker);
        Application.Run(context);

        // The message loop has ended (Stop, or Windows signing the user out): stop the Api before the process ends.
        // Off this thread, so the Api's own awaits do not wait for a message loop that no longer runs.
        Task.Run(context.ShutDownServerAsync).GetAwaiter().GetResult();
    }
}
