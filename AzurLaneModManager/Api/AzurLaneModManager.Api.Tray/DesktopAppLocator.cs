namespace AzurLaneModManager.Api.Tray;

/// <summary>
/// Where the desktop app is, seen from the tray program.
/// As they are packed, the tray program is in an "Api" directory: inside the desktop app's directory in a build, so the desktop app is one directory up, and next to the
///  "DesktopApp" directory in a release (Scripts/publish-release.cs).
/// Once the tray program is moved, it no longer knows the desktop app.
/// </summary>
public sealed class DesktopAppLocator
{
    /// <summary>
    /// The desktop app's program file.
    /// </summary>
    public const string ProgramFileName = "AzurLaneModManager.DesktopApp.exe";

    private const string ReleaseDirectoryName = "DesktopApp";

    /// <summary>
    /// The desktop app's program for a tray program in <paramref name="trayDirectory"/>, or null when it is not there (the tray program was moved, or runs from its own
    ///  build output).
    /// </summary>
    public string? Find(string trayDirectory)
    {
        string fullTrayDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(trayDirectory));
        string? parentDirectory = Path.GetDirectoryName(fullTrayDirectory);
        if (parentDirectory is null)
            return null;

        string buildProgramPath = Path.Combine(parentDirectory, ProgramFileName);
        if (File.Exists(buildProgramPath))
            return buildProgramPath;

        string releaseProgramPath = Path.Combine(parentDirectory, ReleaseDirectoryName, ProgramFileName);

        return File.Exists(releaseProgramPath) ? releaseProgramPath : null;
    }
}
