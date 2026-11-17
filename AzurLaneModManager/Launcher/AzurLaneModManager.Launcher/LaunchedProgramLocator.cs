using AzurLaneModManager.Releases;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Finds the program a launcher starts, in its directory of the release next to the launcher.
/// </summary>
public sealed class LaunchedProgramLocator
{
    /// <summary>
    /// The path of <paramref name="program"/> in the release next to the launcher, or null when it is not there.
    /// </summary>
    /// <param name="launcherDirectory">The directory the launcher is in.</param>
    /// <param name="program">The program to find.</param>
    public string? Find(string launcherDirectory, LaunchedProgram program)
    {
        string programPath = Path.GetFullPath(Path.Combine(launcherDirectory, ReleaseLayout.ProgramDirectoryNames[program], ReleaseLayout.ProgramFileNames[program]));

        return File.Exists(programPath) ? programPath : null;
    }
}
