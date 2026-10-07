using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Importing.Models.Planning;

namespace AzurLaneModManager.Importing.Rules;

/// <summary>
/// What kind of mod a proposed mod is, judged by its bundles: a skin (live2d, dynamic or static), or a loading or login
/// screen background, and its tags. Every check looks at the game directory a bundle goes to
/// (<see cref="ProposedFile.GameDirectory"/>), never at the name of the directory it was imported from.
/// </summary>
internal static class ModCategoryUtility
{
    /// <summary>
    /// The category and subcategory of a mod with these files. A file whose game directory is unknown leaves the category
    /// open. All files in the loading backgrounds directory make a loading screen, or a login screen when the name or a
    /// file starts with "login". Otherwise it is a skin: live2d with a live2d bundle, dynamic with a spinepainting bundle,
    /// else static.
    /// </summary>
    internal static (string Category, string? SubCategory) Classify(string name, IReadOnlyList<ProposedFile> files)
    {
        if (files.Any(file => file.GameDirectory is null))
            return (string.Empty, null);

        if (files.All(file => file.GameDirectory == AzurLaneFileConstants.BundleDirectories.LoadingBackgrounds))
            return (IsLogin(name, files) ? ModConstants.Categories.LoginScreen : ModConstants.Categories.LoadingScreen, null);

        if (HasBundleIn(files, AzurLaneFileConstants.BundleDirectories.Live2D))
            return (ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Live2D);

        if (HasBundleIn(files, AzurLaneFileConstants.BundleDirectories.SpinePainting))
            return (ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Dynamic);

        return (ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Static);
    }

    /// <summary>
    /// The tags the bundles give: "live2d" with a live2d bundle, "dynamic" with a spinepainting bundle, both when it has
    /// both, and none otherwise.
    /// </summary>
    internal static List<string> GetTags(IReadOnlyList<ProposedFile> files)
    {
        List<string> tags = [];

        if (HasBundleIn(files, AzurLaneFileConstants.BundleDirectories.Live2D))
            tags.Add(ModConstants.SkinSubCategories.Live2D);

        if (HasBundleIn(files, AzurLaneFileConstants.BundleDirectories.SpinePainting))
            tags.Add(ModConstants.SkinSubCategories.Dynamic);

        return tags;
    }

    private static bool HasBundleIn(IReadOnlyList<ProposedFile> files, string gameDirectory) =>
        files.Any(file => file.GameDirectory == gameDirectory);

    private static bool IsLogin(string name, IReadOnlyList<ProposedFile> files) =>
        name.StartsWith(ImportingConstants.LoadingBackgroundPrefixes.Login, StringComparison.OrdinalIgnoreCase)
        || files.Any(file => file.FileName.StartsWith(ImportingConstants.LoadingBackgroundPrefixes.Login, StringComparison.OrdinalIgnoreCase));
}
