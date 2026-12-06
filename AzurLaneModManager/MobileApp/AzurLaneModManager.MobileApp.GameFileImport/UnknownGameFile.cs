namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// A file in the game that is not the game's own, and that no library mod has: a modded file copied in by hand or with another tool.
/// </summary>
public sealed class UnknownGameFile
{
    /// <summary>
    /// The file's path relative to the game's files root, as a mod file's target path is: "AssetBundles/painting/adiliao_2".
    /// </summary>
    public string TargetPath { get; }

    /// <summary>
    /// The file's size in bytes.
    /// </summary>
    public long Length { get; }

    /// <summary>
    /// When the file was last written, as the game's file listing says.
    /// </summary>
    public DateTimeOffset LastWriteTime { get; }

    /// <summary>
    /// Why it is not the game's own.
    /// </summary>
    public UnknownGameFileReason Reason { get; }

    public UnknownGameFile(string targetPath, long length, DateTimeOffset lastWriteTime, UnknownGameFileReason reason)
    {
        TargetPath = targetPath;
        Length = length;
        LastWriteTime = lastWriteTime;
        Reason = reason;
    }
}
