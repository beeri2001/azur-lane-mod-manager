using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Reviewing;

/// <summary>
/// Checks the mods of an import review before anything is uploaded: every imported mod needs valid metadata (a name, a
/// known category and, for a skin, a known subcategory; <see cref="ModMetadataValidator"/>), a name that is used once in
/// the import and is not taken on the mod server yet (the mod server refuses a taken name), for a skin exactly one ship
/// (any other mod may have any number), and, when it needs one
/// (<see cref="ReviewedMod.NeedsCheck"/>), the user's check. Names are compared as
/// <see cref="ModMetadataValidator.NameComparer"/> compares them.
/// </summary>
public sealed class ImportReviewValidator
{
    private static readonly IReadOnlyDictionary<ModMetadataProblem, ModReviewProblem> ReviewProblemsByMetadataProblem = new Dictionary<ModMetadataProblem, ModReviewProblem>
    {
        [ModMetadataProblem.NameMissing] = ModReviewProblem.NameMissing,
        [ModMetadataProblem.CategoryMissing] = ModReviewProblem.CategoryMissing,
        [ModMetadataProblem.CategoryUnknown] = ModReviewProblem.CategoryUnknown,
        [ModMetadataProblem.SubCategoryMissing] = ModReviewProblem.SubCategoryMissing,
        [ModMetadataProblem.SubCategoryUnknown] = ModReviewProblem.SubCategoryUnknown,
        [ModMetadataProblem.ShipMissing] = ModReviewProblem.ShipMissing,
        [ModMetadataProblem.MoreThanOneShip] = ModReviewProblem.MoreThanOneShip
    };

    private readonly ModMetadataValidator _metadataValidator;

    public ImportReviewValidator(ModMetadataValidator metadataValidator)
    {
        _metadataValidator = metadataValidator;
    }

    /// <summary>
    /// The problems of each of <paramref name="mods"/>, in the same order; none for a mod that is left out, whose name
    /// clashes with nothing either.
    /// </summary>
    /// <param name="mods">The mods of the review.</param>
    /// <param name="takenNames">The names taken on the mod server: its library's mods and its unfinished uploads.</param>
    public IReadOnlyList<IReadOnlyList<ModReviewProblem>> Validate(IReadOnlyList<ReviewedMod> mods, IReadOnlyCollection<string> takenNames)
    {
        HashSet<string> takenNameSet = new HashSet<string>(takenNames.Select(_metadataValidator.NormalizeName), _metadataValidator.NameComparer);
        Dictionary<string, int> importedNameCounts = new Dictionary<string, int>(_metadataValidator.NameComparer);
        foreach (ReviewedMod mod in mods)
        {
            if (!mod.IsIncluded)
                continue;

            string name = _metadataValidator.NormalizeName(mod.Draft.Name);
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

    private IReadOnlyList<ModReviewProblem> FindProblems(ReviewedMod mod, HashSet<string> takenNames, Dictionary<string, int> importedNameCounts)
    {
        List<ModReviewProblem> problems = [];
        if (!mod.IsIncluded)
            return problems;

        IReadOnlyList<ModMetadataProblem> metadataProblems = _metadataValidator.FindProblems(mod.Draft.Name, mod.Draft.Category, mod.Draft.SubCategory);
        string name = _metadataValidator.NormalizeName(mod.Draft.Name);
        if (metadataProblems.Contains(ModMetadataProblem.NameMissing))
            problems.Add(ModReviewProblem.NameMissing);
        else if (takenNames.Contains(name))
            problems.Add(ModReviewProblem.NameTaken);
        else if (importedNameCounts[name] > 1)
            problems.Add(ModReviewProblem.NameUsedTwice);

        IEnumerable<ModReviewProblem> kindProblemQuery =
            from metadataProblem in metadataProblems
            where metadataProblem != ModMetadataProblem.NameMissing
            select ReviewProblemsByMetadataProblem[metadataProblem];

        List<ModReviewProblem> kindProblems = kindProblemQuery.ToList();
        problems.AddRange(kindProblems);

        ModMetadataProblem? shipProblem = _metadataValidator.FindShipProblem(mod.Draft.Category, mod.Draft.ShipIds);
        if (shipProblem is not null)
            problems.Add(ReviewProblemsByMetadataProblem[shipProblem.Value]);

        if (mod.NeedsCheck && !mod.IsChecked)
            problems.Add(ModReviewProblem.NotChecked);

        return problems;
    }
}
