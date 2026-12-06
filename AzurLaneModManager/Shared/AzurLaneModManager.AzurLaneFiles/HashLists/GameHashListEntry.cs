namespace AzurLaneModManager.AzurLaneFiles.HashLists;

/// <summary>
/// One of the game's own files, as its hash lists name it.
/// </summary>
public sealed class GameHashListEntry
{
    /// <summary>
    /// The file's path relative to the game's files root, as a mod file's target path is: "AssetBundles/painting/adiliao_2_bj_tex".
    /// </summary>
    public string TargetPath { get; }

    /// <summary>
    /// The size of the game's own file, in bytes.
    /// </summary>
    public long Length { get; }

    /// <summary>
    /// The MD5 of the game's own file, lowercase hex.
    /// </summary>
    public string Md5 { get; }

    public GameHashListEntry(string targetPath, long length, string md5)
    {
        TargetPath = targetPath;
        Length = length;
        Md5 = md5;
    }
}
