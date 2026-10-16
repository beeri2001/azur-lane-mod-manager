namespace AzurLaneModManager.Api.Tray;

/// <summary>
/// Where the desktop app is, seen from the tray program. As they are packed, the tray program is in a directory next to
/// the desktop app's program (the "Api" directory), so the desktop app is one directory up. Once the tray program is
/// moved, it no longer knows the desktop app.
/// </summary>
public static class DesktopAppLocation
{
    /// <summary>
    /// The desktop app's program file.
    /// </summary>
    public const string ProgramFileName = "AzurLaneModManager.DesktopApp.exe";

    /// <summary>
    /// The desktop app's program for a tray program in <paramref name="trayDirectory"/>, or null when it is not there
    /// (the tray program was moved, or runs from its own build output).
    /// </summary>
    public static string? Find(string trayDirectory)
    {
        string fullTrayDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(trayDirectory));
        string? parentDirectory = Path.GetDirectoryName(fullTrayDirectory);
        if (parentDirectory is null)
            return null;

        string programPath = Path.Combine(parentDirectory, ProgramFileName);

        return File.Exists(programPath) ? programPath : null;
    }
}
