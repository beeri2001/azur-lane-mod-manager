namespace AzurLaneModManager.Importing.Models.Formats;

/// <summary>
/// A file a format found in a mod folder, and where in the game it goes.
/// </summary>
public sealed class DiscoveredFile
{
    public string SourcePath { get; }

    /// <summary>
    /// Path in the game, relative to the game's files root, for example <c>AssetBundles/live2d/tiancheng_cv_2</c>.
    /// </summary>
    public string TargetPath { get; }

    public DiscoveredFile(string sourcePath, string targetPath)
    {
        SourcePath = sourcePath;
        TargetPath = targetPath;
    }
}
