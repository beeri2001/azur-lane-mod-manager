namespace AzurLaneModManager.Launcher;

/// <summary>
/// The release directory's shape (Scripts/publish-release.cs): each program's directory, its program file, and its launcher at the top.
/// A program's update directory, in Update\, has its directory's name too.
/// </summary>
public static class ReleaseLayout
{
    public static readonly IReadOnlyDictionary<LaunchedProgram, string> ProgramDirectoryNames = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = "DesktopApp",
        [LaunchedProgram.ModServer] = "Api"
    };

    public static readonly IReadOnlyDictionary<LaunchedProgram, string> ProgramFileNames = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = "AzurLaneModManager.DesktopApp.exe",
        [LaunchedProgram.ModServer] = "AzurLaneModManager.Api.Tray.exe"
    };

    public static readonly IReadOnlyDictionary<LaunchedProgram, string> LauncherFileNames = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = "AzurLaneModManager - Desktop.exe",
        [LaunchedProgram.ModServer] = "AzurLaneModManager - Api.exe"
    };
}
