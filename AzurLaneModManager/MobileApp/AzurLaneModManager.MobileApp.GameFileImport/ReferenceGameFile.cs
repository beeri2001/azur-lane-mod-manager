namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// One of the game's own layout files of a modded painting, which the phone sends with the painting's layers as a reference file: the desktop app's preview puts the
///  layers together with it (user, 2026-12-01).
/// It is no part of a mod, and never remembered as sent.
/// </summary>
public sealed class ReferenceGameFile
{
    /// <summary>
    /// The file's path relative to the game's files root: "AssetBundles/painting/adiliao_2".
    /// </summary>
    public string TargetPath { get; }

    /// <summary>
    /// The file's size in bytes.
    /// </summary>
    public long Length { get; }

    public ReferenceGameFile(string targetPath, long length)
    {
        TargetPath = targetPath;
        Length = length;
    }
}
