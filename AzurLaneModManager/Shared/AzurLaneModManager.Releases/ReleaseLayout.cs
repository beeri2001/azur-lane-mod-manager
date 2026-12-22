namespace AzurLaneModManager.Releases;

/// <summary>
/// The release directory's shape (Scripts/publish-release.cs): each program's directory, its program file, and its launcher at the top.
/// A program's update directory, in <see cref="UpdateDirectoryName"/>, has its directory's name too, and holds its new directory and its new launcher.
/// The start script of a Linux release (<see cref="StartScript"/>) has these names written out.
/// </summary>
public static class ReleaseLayout
{
    /// <summary>
    /// The directory at the top of the release directory that holds each program's update directory.
    /// </summary>
    public const string UpdateDirectoryName = "Update";

    /// <summary>
    /// The directory a release's archive holds everything in.
    /// </summary>
    public const string ArchiveDirectoryName = "AzurLaneModManager";

    /// <summary>
    /// The journal a launcher keeps in a program's update directory while it swaps in the new version; it is there until the swap is finished or undone.
    /// </summary>
    public const string SwapJournalFileName = "swap-journal.txt";

    public static readonly IReadOnlyDictionary<LaunchedProgram, string> ProgramDirectoryNames = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = "DesktopApp",
        [LaunchedProgram.ModServer] = "Api",
        [LaunchedProgram.LinuxModServer] = "Api"
    };

    public static readonly IReadOnlyDictionary<LaunchedProgram, string> ProgramFileNames = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = "AzurLaneModManager.DesktopApp.exe",
        [LaunchedProgram.ModServer] = "AzurLaneModManager.Api.Tray.exe",
        [LaunchedProgram.LinuxModServer] = "AzurLaneModManager.Api"
    };

    public static readonly IReadOnlyDictionary<LaunchedProgram, string> LauncherFileNames = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = "AzurLaneModManager - Desktop.exe",
        [LaunchedProgram.ModServer] = "AzurLaneModManager - Api.exe",
        [LaunchedProgram.LinuxModServer] = "azurlanemodmanager-api.sh"
    };
}
