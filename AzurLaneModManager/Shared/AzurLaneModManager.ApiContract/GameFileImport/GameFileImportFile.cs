namespace AzurLaneModManager.ApiContract.GameFileImport;

/// <summary>
/// One of the game files the phone sent to import, as the mod server holds it in the pending import (<see cref="Requests.GameFileImport.GetGameFileImportRequest"/>).
/// The size and the time it was received tell whether the phone sent it again since: <see cref="Requests.GameFileImport.DeleteGameFileImportFilesRequest"/> only
///  deletes a file that still has both.
/// </summary>
public sealed class GameFileImportFile
{
    /// <summary>
    /// The file's path relative to the game's files root, as a mod file's target path is: "AssetBundles/painting/adiliao_2".
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    /// <summary>
    /// Whether it is a reference file: one of the game's own layout files the phone sends with a modded painting's layers, for the preview of the painting, which is
    ///  no part of a mod (user, 2026-12-01).
    /// A reference file and a file can have the same target path.
    /// </summary>
    public bool IsReference { get; set; }

    /// <summary>
    /// The file's size in bytes.
    /// </summary>
    public long Length { get; set; }

    /// <summary>
    /// When the mod server finished receiving the file.
    /// </summary>
    public DateTimeOffset ReceivedAt { get; set; }
}
