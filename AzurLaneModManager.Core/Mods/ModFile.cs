namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// One game file a mod replaces. The file's bytes are never part of this model, they are fetched separately.
/// </summary>
public class ModFile
{
    public Guid Id { get; set; }

    public Guid ModId { get; set; }

    /// <summary>
    /// Path of the file in the game, relative to the game's files root, for example
    /// <c>AssetBundles/live2d/tiancheng_cv_2</c>.
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of the file's content, lowercase hex. The last-known hash, used to notice the file changing.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;

    public long ContentLength { get; set; }

    /// <summary>
    /// The known skin file this replaces, when this is a skin mod.
    /// </summary>
    public Guid? SkinFileId { get; set; }
}
