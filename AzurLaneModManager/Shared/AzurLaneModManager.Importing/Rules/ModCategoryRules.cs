using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Rules;

/// <summary>
/// What kind of mod a proposed mod is, judged by its bundles: a skin (live2d, dynamic or static), or a loading or login
/// screen background, and its tags. Every check looks at the game directory a bundle goes to
/// (<see cref="ProposedFile.GameDirectory"/>), never at the name of the directory it was imported from.
/// </summary>
internal static class ModCategoryRules
{
    // The same rule as the review's and the mod details' when a mod becomes a skin.
    private static readonly SkinAnimationClassifier SkinAnimations = new SkinAnimationClassifier();

    // The same rule as the details page's when a mod's files change.
    private static readonly ModCategoryClassifier Categories = new ModCategoryClassifier();

    /// <summary>
    /// The category and subcategory of a mod with these files, which are of one type of mod
    /// (<see cref="ModCategoryClassifier"/>); a skin is animated as <see cref="SkinAnimationClassifier"/> judges. A file
    /// whose game directory is unknown, or files of more than one type or of none, leave the category open.
    /// </summary>
    internal static (string Category, string? SubCategory) Classify(IReadOnlyList<ProposedFile> files)
    {
        if (files.Any(file => file.GameDirectory is null))
            return (string.Empty, null);

        List<string?> categories = files.Select(GetCategory).Distinct().ToList();
        if (categories.Count != 1 || categories[0] is null)
            return (string.Empty, null);

        string category = categories[0]!;
        return category == ModConstants.Categories.Skin ? (category, SkinAnimations.Classify(files.Select(file => file.GameDirectory))) : (category, null);
    }

    /// <summary>
    /// The category of one file (<see cref="ModCategoryClassifier.Classify"/>); null when no type claims it.
    /// </summary>
    internal static string? GetCategory(ProposedFile file) =>
        Categories.Classify(file.GameDirectory!, file.FileName);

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
}
