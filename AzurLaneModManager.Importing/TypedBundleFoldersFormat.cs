using System.Text.RegularExpressions;
using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.Importing;

/// <summary>
/// A folder per mod, holding a folder per kind of game file (<c>live2d</c>, <c>painting</c>, <c>paintingface</c>,
/// <c>shipyardicon</c>, <c>spinepainting</c>, ...) with the bundle files inside:
/// <code>Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2</code>
/// A mod folder is any folder whose subfolders all hold only files. Trailing <c>[tags]</c> in the folder name become
/// the mod's tags (the first is the category), and an image in the mod folder becomes the preview.
/// A mod is only imported when every folder with files in it is a real game folder (see <see cref="KnownGameFolders"/>);
/// otherwise it is reported as invalid and not imported, so a misspelled folder cannot end up as a target path that
/// does not exist in the game.
/// </summary>
public sealed partial class TypedBundleFoldersFormat : IModFolderFormat
{
    private const string GameBundlesFolder = "AssetBundles";
    private const string SkinCategory = "skin";
    private const string LoadingCategory = "loading-screen";
    private const string LoginCategory = "login-screen";
    private static readonly string Live2dSubCategory = SkinSubType.Live2D.ToValue();
    private static readonly string DynamicSubCategory = SkinSubType.Dynamic.ToValue();
    private static readonly string StaticSubCategory = SkinSubType.Static.ToValue();

    // Folders of the game's AssetBundles that mods put files in. Taken from the game's own AssetBundles folder
    // (2026-09-25); a mod using any other folder name (a typo, "texture2d", "live2d backup", ...) is invalid and not
    // imported. Add a name here once it is confirmed to exist in the game.
    private static readonly HashSet<string> KnownGameFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "live2d", "painting", "paintingface", "paintings", "shipyardicon", "spinepainting", "loadingbg", "herohrzicon", "squareicon", "storyicon"
    };

    private static readonly string[] PreviewImageExtensions = [".png", ".jpg", ".jpeg", ".webp"];

    public string Name => "typed-bundles";

    public string Description => "A folder per mod, with a folder per bundle type (live2d, painting, ...) holding the bundle files.";

    public IEnumerable<DiscoveryResult> Discover(string rootFolder)
    {
        foreach (string modFolder in FindModFolders(rootFolder))
            yield return ReadMod(modFolder);
    }

    private static IEnumerable<string> FindModFolders(string folder)
    {
        string[] subfolders = Directory.GetDirectories(folder);

        // A mod folder's subfolders (the bundle types) hold only files; a folder of mods has subfolders with subfolders.
        // A folder that has a game folder in it is meant as a mod folder even when it is malformed, so it is returned
        // (and reported as invalid when read) instead of being searched further and silently dropped.
        if (subfolders.Length > 0 && (subfolders.Any(IsGameFolder) || subfolders.All(IsFolderWithoutSubfolders)))
        {
            yield return folder;
            yield break;
        }

        foreach (string subfolder in subfolders)
        {
            foreach (string modFolder in FindModFolders(subfolder))
                yield return modFolder;
        }
    }

    private static bool IsFolderWithoutSubfolders(string folder) =>
        Directory.GetDirectories(folder).Length == 0;

    private static bool IsGameFolder(string folder) =>
        KnownGameFolders.Contains(Path.GetFileName(folder));

    private static DiscoveryResult ReadMod(string modFolder)
    {
        List<DiscoveredFile> files = [];

        foreach (string typeFolder in Directory.GetDirectories(modFolder))
        {
            string typeName = Path.GetFileName(typeFolder);

            if (Directory.GetDirectories(typeFolder).Length > 0)
                return DiscoveryResult.Invalid(modFolder, $"the folder '{typeName}' contains subfolders, the files must be directly in it");

            string[] bundleFiles = Directory.GetFiles(typeFolder).Where(IsBundleFile).ToArray();

            if (bundleFiles.Length == 0)
                continue;

            if (!KnownGameFolders.Contains(typeName))
                return DiscoveryResult.Invalid(modFolder, $"the folder '{typeName}' is not a game folder");

            foreach (string filePath in bundleFiles)
                files.Add(new DiscoveredFile(filePath, $"{GameBundlesFolder}/{typeName}/{Path.GetFileName(filePath)}"));
        }

        if (files.Count == 0)
            return DiscoveryResult.Skipped(modFolder, "no bundle files in it");

        (string folderName, List<string> tags) = SplitTags(Path.GetFileName(modFolder));
        string name = IsGenericFolderName(folderName) ? $"{Path.GetFileName(Path.GetDirectoryName(modFolder))} {folderName}" : folderName;

        (string category, string? subCategory) = Classify(name, tags, files);

        return DiscoveryResult.ForMod(new DiscoveredMod(name, category, subCategory, tags, ReadShipName(name), FindPreviewImage(modFolder), files));
    }

    // What kind of mod it is: a skin (live2d, dynamic or static) or a loading or login screen background. A [live2d] or
    // [dynamic] tag in the folder name says which kind of skin; without one, the folders in the mod say it.
    private static (string Category, string? SubCategory) Classify(string name, List<string> tags, List<DiscoveredFile> files)
    {
        if (files.All(file => IsIn(file, "loadingbg")))
        {
            bool isLogin = name.Contains("login", StringComparison.OrdinalIgnoreCase) || files.Any(file => Path.GetFileName(file.TargetPath).StartsWith("login", StringComparison.OrdinalIgnoreCase));

            return (isLogin ? LoginCategory : LoadingCategory, null);
        }

        string? taggedSubCategory = tags.FirstOrDefault(tag => tag == Live2dSubCategory || tag == DynamicSubCategory);
        if (taggedSubCategory is not null)
            return (SkinCategory, taggedSubCategory);

        if (files.Any(file => IsIn(file, "live2d")))
            return (SkinCategory, Live2dSubCategory);

        return (SkinCategory, files.Any(file => IsIn(file, "spinepainting")) ? DynamicSubCategory : StaticSubCategory);

        static bool IsIn(DiscoveredFile file, string gameFolder) =>
            file.TargetPath.StartsWith($"{GameBundlesFolder}/{gameFolder}/", StringComparison.Ordinal);
    }

    // Game bundles have no file extension; anything with one (notes, images) is not part of the mod itself.
    private static bool IsBundleFile(string filePath) =>
        Path.GetExtension(filePath).Length == 0 && new FileInfo(filePath).Length > 0;

    // "Some Mod [live2d] [dynamic]" -> ("Some Mod", ["live2d", "dynamic"])
    private static (string Name, List<string> Tags) SplitTags(string folderName)
    {
        List<string> tags = [];
        string remaining = folderName.Trim();
        Match tagMatch = TrailingTagPattern().Match(remaining);

        while (tagMatch.Success && tagMatch.Index > 0)
        {
            tags.Insert(0, tagMatch.Groups[1].Value.Trim().ToLowerInvariant());
            remaining = remaining[..tagMatch.Index].TrimEnd();
            tagMatch = TrailingTagPattern().Match(remaining);
        }

        return (remaining, tags.Where(tag => tag.Length > 0).ToList());
    }

    // Folder names that only mean something next to their parent: "v1", "v2.1", "JPCN", "Global".
    private static bool IsGenericFolderName(string folderName) =>
        VersionPattern().IsMatch(folderName) || RegionCodePattern().IsMatch(folderName);

    // "Amagi(CV) - Throne of Fallen Petals Mod" -> "Amagi(CV)"; names without " - " give no ship.
    private static string? ReadShipName(string modName)
    {
        int separator = modName.IndexOf(" - ", StringComparison.Ordinal);

        return separator > 0 ? modName[..separator].Trim() : null;
    }

    // Mod folders can hold several images (a preview, the full artwork, ...). Images named like a preview win; among
    // the rest the smallest is taken, since the preview is fetched for every mod when syncing to the phone.
    private static string? FindPreviewImage(string modFolder)
    {
        IOrderedEnumerable<string> query =
            from imagePath in Directory.GetFiles(modFolder)
            where HasPreviewImageExtension(imagePath)
            orderby IsNamedLikePreview(imagePath) descending, new FileInfo(imagePath).Length
            select imagePath;

        return query.FirstOrDefault();
    }

    // "p.png", "preview.png" and "chicheng_6_rw-pic.png" are previews.
    private static bool IsNamedLikePreview(string imagePath)
    {
        string name = Path.GetFileNameWithoutExtension(imagePath);

        return name.Equals("p", StringComparison.OrdinalIgnoreCase)
            || name.Equals("preview", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith("-pic", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasPreviewImageExtension(string filePath) =>
        PreviewImageExtensions.Contains(Path.GetExtension(filePath), StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"\[([^\[\]]*)\]\s*$")]
    private static partial Regex TrailingTagPattern();

    [GeneratedRegex(@"^v\d+([._]\d+)*$", RegexOptions.IgnoreCase)]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"^([A-Z]{2,6}|Global)$")]
    private static partial Regex RegionCodePattern();
}
