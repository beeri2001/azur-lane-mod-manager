namespace AzurLaneModManager.Mods;

/// <summary>
/// The rules a mod's metadata follows, the same for every client that sends a mod to the mod server (the import review,
/// the editing of a mod): a name, a known category, for a skin a known subcategory, and for a skin exactly one ship
/// (<see cref="FindShipProblem"/>). Names are compared ignoring
/// leading and trailing spaces, which are not sent, and letter case, so the library never holds two mods told apart only
/// by it. Whether a name is taken is the caller's to check, with <see cref="NameComparer"/>.
/// </summary>
public sealed class ModMetadataValidator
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
    /// Compares names that went through <see cref="NormalizeName"/>: two names it finds equal are the same mod's name.
    /// </summary>
    public StringComparer NameComparer { get; } = StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// The problems of a mod with this <paramref name="name"/>, <paramref name="category"/> and
    /// <paramref name="subCategory"/>; none when they are valid.
    /// </summary>
    public IReadOnlyList<ModMetadataProblem> FindProblems(string name, string category, string? subCategory)
    {
        List<ModMetadataProblem> problems = [];
        if (NormalizeName(name).Length == 0)
            problems.Add(ModMetadataProblem.NameMissing);

        ModMetadataProblem? kindProblem = FindKindProblem(category, subCategory);
        if (kindProblem is not null)
            problems.Add(kindProblem.Value);

        return problems;
    }

    /// <summary>
    /// The problem with the ships <paramref name="shipIds"/> of a mod of <paramref name="category"/>, or null when there
    /// is none: a skin is for exactly one ship, any other mod for any number.
    /// </summary>
    public ModMetadataProblem? FindShipProblem(string category, IReadOnlyCollection<int> shipIds)
    {
        if (category != ModConstants.Categories.Skin)
            return null;

        if (shipIds.Count == 0)
            return ModMetadataProblem.ShipMissing;

        return shipIds.Count > 1 ? ModMetadataProblem.MoreThanOneShip : null;
    }

    /// <summary>
    /// <paramref name="name"/> as it is sent and compared: without leading and trailing spaces.
    /// </summary>
    public string NormalizeName(string name) =>
        name.Trim();

    // A skin needs one of the skin subcategories; the other categories take none.
    private static ModMetadataProblem? FindKindProblem(string category, string? subCategory)
    {
        bool hasSubCategory = !string.IsNullOrEmpty(subCategory);

        if (string.IsNullOrEmpty(category))
            return ModMetadataProblem.CategoryMissing;

        if (!KnownCategories.Contains(category))
            return ModMetadataProblem.CategoryUnknown;

        if (category != ModConstants.Categories.Skin && hasSubCategory)
            return ModMetadataProblem.SubCategoryUnknown;

        if (category == ModConstants.Categories.Skin && !hasSubCategory)
            return ModMetadataProblem.SubCategoryMissing;

        if (category == ModConstants.Categories.Skin && !KnownSkinSubCategories.Contains(subCategory!))
            return ModMetadataProblem.SubCategoryUnknown;

        return null;
    }
}
