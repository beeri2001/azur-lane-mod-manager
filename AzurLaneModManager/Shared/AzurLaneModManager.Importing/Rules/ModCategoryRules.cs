using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;

namespace AzurLaneModManager.Importing.Rules;

/// <summary>
/// What kind of mod a proposed mod is, judged by its bundles: a skin (live2d, dynamic or static), or a loading or login
/// screen background. Every check looks at the game directory a bundle goes to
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

        IEnumerable<string?> query =
            from file in files
            select GetCategory(file);

        List<string?> categories = query.Distinct().ToList();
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
    /// Whether a mod of <paramref name="category"/> holds files of <paramref name="filesCategory"/>
    /// (<see cref="ModCategoryClassifier.CanHold"/>).
    /// </summary>
    internal static bool CanHold(string category, string filesCategory) =>
        Categories.CanHold(category, filesCategory);
}
