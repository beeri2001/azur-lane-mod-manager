namespace AzurLaneModManager.Core.AzurLaneFiles;

/// <summary>
/// Where the game's own files live on the phone.
/// </summary>
public static class AzurLaneGamePaths
{
    private const string StorageRoot = "/storage/emulated/0";
    private const string AndroidDataPath = "Android/data";
    private const string FilesSubdirectory = "files";
    private const string AssetBundlesDirectory = "AssetBundles";
    private const string GamePackagePath = $"{StorageRoot}/{AndroidDataPath}/{AzurLaneGame.PackageName}";

    /// <summary>
    /// The game's files directory: .../com.YoStarEN.AzurLane/files
    /// </summary>
    public const string GameFilesPath = $"{GamePackagePath}/{FilesSubdirectory}";

    /// <summary>
    /// The game's AssetBundles directory: .../com.YoStarEN.AzurLane/files/AssetBundles
    /// </summary>
    public const string AssetBundlesPath = $"{GameFilesPath}/{AssetBundlesDirectory}";
}
