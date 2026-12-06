namespace AzurLaneModManager.ApiContract.GameFileImport;

/// <summary>
/// The mod server's answer to a game file the phone sent (<see cref="Requests.GameFileImport.UploadGameFileImportFileRequest"/>): what it stored, so the phone can
///  check that all of the file arrived before it counts the file as sent.
/// </summary>
public sealed class GameFileImportReceipt
{
    /// <summary>
    /// The file's path relative to the game's files root.
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    /// <summary>
    /// The size of what was stored, in bytes.
    /// </summary>
    public long Length { get; set; }

    /// <summary>
    /// The SHA-256 of what was stored, lowercase hex.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;
}
