namespace AzurLaneModManager.Launcher;

/// <summary>
/// Finds the program a launcher starts, in its directory of the release next to the launcher.
/// </summary>
public sealed class LaunchedProgramLocator
{
    // The release's shape (Scripts/publish-release.cs).
    private static readonly IReadOnlyDictionary<LaunchedProgram, string> RelativePaths = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = Path.Combine("DesktopApp", "AzurLaneModManager.DesktopApp.exe"),
        [LaunchedProgram.ModServer] = Path.Combine("Api", "AzurLaneModManager.Api.Tray.exe")
    };

    /// <summary>
    /// The path of <paramref name="program"/> in the release next to the launcher, or null when it is not there.
    /// </summary>
    /// <param name="launcherDirectory">The directory the launcher is in.</param>
    /// <param name="program">The program to find.</param>
    public string? Find(string launcherDirectory, LaunchedProgram program)
    {
        string programPath = Path.GetFullPath(Path.Combine(launcherDirectory, RelativePaths[program]));

        return File.Exists(programPath) ? programPath : null;
    }
}
