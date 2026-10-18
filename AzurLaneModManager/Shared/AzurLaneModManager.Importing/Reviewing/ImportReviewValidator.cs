using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Reviewing;

/// <summary>
/// Checks the mods of an import review before anything is uploaded: every imported mod needs a name that is used once in
/// the import and is not taken on the mod server yet (the mod server refuses a taken name), a known category (and, for a
/// skin, a known subcategory), a game directory for every file, and, when it was split from a dump, the user's check.
/// Names are compared ignoring leading and trailing spaces, which are not sent, and letter case, so the library never
/// holds two mods told apart only by it.
/// </summary>
public sealed class ImportReviewValidator
{
    private static readonly IReadOnlySet<string> KnownCategories = new HashSet<string>
    {
        ModConstants.Categories.Skin,
        ModConstants.Categories.LoadingScreen,
        ModConstants.Categories.LoginScreen
    };

    private static readonly IReadOnlySet<string> KnownSkinSubCategories = new HashSet<string>
    {
        ModConstants.SkinSubCategories.Static,
        ModConstants.SkinSubCategories.Dynamic,
        ModConstants.SkinSubCategories.Live2D
    };

    /// <summary>
    /// The problems of each of <paramref name="mods"/>, in the same order; none for a mod that is left out, whose name
    /// clashes with nothing either.
    /// </summary>
    /// <param name="mods">The mods of the review.</param>
    /// <param name="takenNames">The names taken on the mod server: its library's mods and its unfinished uploads.</param>
    public IReadOnlyList<IReadOnlyList<ModReviewProblem>> Validate(IReadOnlyList<ReviewedMod> mods, IReadOnlyCollection<string> takenNames)
    {
        HashSet<string> takenNameSet = new HashSet<string>(takenNames.Select(NormalizeName), StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> importedNameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (ReviewedMod mod in mods)
        {
            if (!mod.IsIncluded)
                continue;

            string name = NormalizeName(mod.Draft.Name);
            importedNameCounts[name] = importedNameCounts.GetValueOrDefault(name) + 1;
        }

        IEnumerable<IReadOnlyList<ModReviewProblem>> problemQuery =
            from mod in mods
            select FindProblems(mod, takenNameSet, importedNameCounts);

        return problemQuery.ToList();
    }

    /// <summary>
    /// Where a mod with these <paramref name="problems"/> stands.
    /// </summary>
    public ModReviewState GetState(ReviewedMod mod, IReadOnlyList<ModReviewProblem> problems)
    {
        if (!mod.IsIncluded)
            return ModReviewState.Excluded;

        if (problems.Count == 0)
            return ModReviewState.Ready;

        return problems.All(problem => problem == ModReviewProblem.NotChecked) ? ModReviewState.ToCheck : ModReviewState.Invalid;
    }

    private static IReadOnlyList<ModReviewProblem> FindProblems(ReviewedMod mod, HashSet<string> takenNames, Dictionary<string, int> importedNameCounts)
    {
        List<ModReviewProblem> problems = [];
        if (!mod.IsIncluded)
            return problems;

        string name = NormalizeName(mod.Draft.Name);
        if (name.Length == 0)
            problems.Add(ModReviewProblem.NameMissing);
        else if (takenNames.Contains(name))
            problems.Add(ModReviewProblem.NameTaken);
        else if (importedNameCounts[name] > 1)
            problems.Add(ModReviewProblem.NameUsedTwice);

        AddKindProblems(mod, problems);

        if (mod.Files.Any(file => file.GameDirectory is null))
            problems.Add(ModReviewProblem.GameDirectoryMissing);

        if (mod.NeedsCheck && !mod.IsChecked)
            problems.Add(ModReviewProblem.NotChecked);

        return problems;
    }

    // A skin needs one of the skin subcategories; the other categories take none.
    private static void AddKindProblems(ReviewedMod mod, List<ModReviewProblem> problems)
    {
        bool hasSubCategory = !string.IsNullOrEmpty(mod.Draft.SubCategory);

        if (string.IsNullOrEmpty(mod.Draft.Category))
            problems.Add(ModReviewProblem.CategoryMissing);
        else if (!KnownCategories.Contains(mod.Draft.Category))
            problems.Add(ModReviewProblem.CategoryUnknown);
        else if (mod.Draft.Category != ModConstants.Categories.Skin && hasSubCategory)
            problems.Add(ModReviewProblem.SubCategoryUnknown);
        else if (mod.Draft.Category == ModConstants.Categories.Skin && !hasSubCategory)
            problems.Add(ModReviewProblem.SubCategoryMissing);
        else if (mod.Draft.Category == ModConstants.Categories.Skin && !KnownSkinSubCategories.Contains(mod.Draft.SubCategory!))
            problems.Add(ModReviewProblem.SubCategoryUnknown);
    }

    private static string NormalizeName(string name) =>
        name.Trim();
}
