namespace AzurLaneModManager.ApiContract.Requests.GameFileImport;

/// <summary>
/// The routes of the pending import: the game files the phone sent, which the desktop app downloads to import.
/// </summary>
public static class GameFileImportRoutes
{
    /// <summary>
    /// The pending import itself: its list of files.
    /// </summary>
    public const string Import = "/game-file-import";

    /// <summary>
    /// One file of the pending import, by its target path.
    /// </summary>
    public const string File = $"{FilesPrefix}{{**targetPath}}";

    /// <summary>
    /// What a file's path starts with, before its target path.
    /// </summary>
    public const string FilesPrefix = "/game-file-import/files/";
}
