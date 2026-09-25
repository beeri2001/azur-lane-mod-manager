namespace AzurLaneModManager.Api.Importing;

/// <summary>
/// Loose loading and login screen backgrounds: single bundle files, such as <c>bg_10</c> or <c>login</c>, each its own
/// mod. The game keeps these in <c>AssetBundles/loadingbg</c>, so that is where they go. Files whose name starts with
/// "login" are login screens, the rest loading screens.
/// </summary>
public sealed class LoadingBackgroundFilesFormat : IModFolderFormat
{
    private const string TargetFolder = "AssetBundles/loadingbg";
    private const string LoginPrefix = "login";
    private const string LoginCategory = "login-screen";
    private const string LoadingCategory = "loading-screen";

    public string Name => "loading-backgrounds";

    public string Description => "Loose loading and login screen background files (bg_10, login, ...), each one a mod, going to AssetBundles/loadingbg.";

    public IEnumerable<DiscoveryResult> Discover(string rootFolder)
    {
        foreach (string filePath in Directory.EnumerateFiles(rootFolder, "*", SearchOption.AllDirectories))
        {
            if (Path.GetExtension(filePath).Length > 0 || new FileInfo(filePath).Length == 0)
                continue;

            string fileName = Path.GetFileName(filePath);
            string folderName = Path.GetFileName(Path.GetDirectoryName(filePath)) ?? string.Empty;
            string category = fileName.StartsWith(LoginPrefix, StringComparison.OrdinalIgnoreCase) ? LoginCategory : LoadingCategory;
            string name = folderName.Length > 0 ? $"{fileName} ({folderName})" : fileName;
            DiscoveredFile file = new(filePath, $"{TargetFolder}/{fileName}");

            yield return DiscoveryResult.ForMod(new DiscoveredMod(name, category, null, [], null, null, [file]));
        }
    }
}
