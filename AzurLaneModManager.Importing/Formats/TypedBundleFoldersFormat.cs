using System.Text.RegularExpressions;
using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Importing.Models.Formats;

namespace AzurLaneModManager.Importing.Formats;

/// <summary>
/// A folder per mod, holding a folder per kind of game file (<c>live2d</c>, <c>painting</c>, <c>paintingface</c>,
/// <c>shipyardicon</c>, <c>spinepainting</c>, ...) with the bundle files inside:
/// <code>Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2</code>
/// A mod folder is any folder whose subfolders all hold only files. Trailing <c>[tags]</c> in the folder name become
/// the mod's tags (the first is the category), and an image in the mod folder becomes the preview.
/// A mod is only imported when every folder with files in it is a real game folder (see <see cref="KnownGameDirectories"/>);
/// otherwise it is reported as invalid and not imported, so a misspelled folder cannot end up as a target path that
/// does not exist in the game.
/// </summary>
public sealed partial class TypedBundleFoldersFormat : IModFolderFormat
{
    private const string GameBundlesFolder = AzurLaneFileConstants.AssetBundlesDirectory;
    private const string SkinCategory = ModConstants.Categories.Skin;
    private const string LoadingCategory = ModConstants.Categories.LoadingScreen;
    private const string LoginCategory = ModConstants.Categories.LoginScreen;
    private const string Live2dSubCategory = ModConstants.SkinSubCategories.Live2D;
    private const string DynamicSubCategory = ModConstants.SkinSubCategories.Dynamic;
    private const string StaticSubCategory = ModConstants.SkinSubCategories.Static;

    private static readonly string[] PreviewImageExtensions =
    [
        ImportingConstants.FileExtensions.Png,
        ImportingConstants.FileExtensions.Jpg,
        ImportingConstants.FileExtensions.Jpeg,
        ImportingConstants.FileExtensions.Webp
    ];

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
        KnownGameDirectories.FindExactMatch(Path.GetFileName(folder)) is not null;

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

            if (KnownGameDirectories.FindExactMatch(typeName) is null)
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
        if (files.All(file => IsIn(file, AzurLaneFileConstants.BundleDirectories.LoadingBackgrounds)))
        {
            const string loginPrefix = ImportingConstants.LoadingBackgroundPrefixes.Login;
            bool isLogin = name.Contains(loginPrefix, StringComparison.OrdinalIgnoreCase) || files.Any(file => Path.GetFileName(file.TargetPath).StartsWith(loginPrefix, StringComparison.OrdinalIgnoreCase));

            return (isLogin ? LoginCategory : LoadingCategory, null);
        }

        string? taggedSubCategory = tags.FirstOrDefault(tag => tag == Live2dSubCategory || tag == DynamicSubCategory);
        if (taggedSubCategory is not null)
            return (SkinCategory, taggedSubCategory);

        if (files.Any(file => IsIn(file, AzurLaneFileConstants.BundleDirectories.Live2D)))
            return (SkinCategory, Live2dSubCategory);

        return (SkinCategory, files.Any(file => IsIn(file, AzurLaneFileConstants.BundleDirectories.SpinePainting)) ? DynamicSubCategory : StaticSubCategory);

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

        return name.Equals(ImportingConstants.PreviewNames.P, StringComparison.OrdinalIgnoreCase)
            || name.Equals(ImportingConstants.PreviewNames.Preview, StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(ImportingConstants.PreviewNames.PicSuffix, StringComparison.OrdinalIgnoreCase);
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
