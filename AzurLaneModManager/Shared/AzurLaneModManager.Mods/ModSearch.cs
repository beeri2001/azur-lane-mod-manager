using System.Globalization;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Mods;

/// <summary>
/// Searching mods: broad (every text a mod has), and forgiving (case, accents and word order do not matter), but with no ranking: a mod either matches or it does not.
/// </summary>
public sealed class ModSearch
{
    private const CompareOptions ForgivingComparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>
    /// The one text a mod is searched in: its name, the English and Japanese names of its ships as <paramref name="ships"/> has them, its category, subcategory,
    ///  description, authors, tags and the names of its files.
    /// The preview, the source link and the ids are left out: they are not something a user types.
    /// </summary>
    public string BuildSearchText(Mod mod, ShipIndex ships) =>
        BuildSearchText(mod.Name, mod.ShipIds, mod.Category, mod.SubCategory, mod.Description, mod.Authors, mod.Tags, mod.Files.Select(file => file.TargetPath), ships);

    /// <summary>
    /// The same text for a mod that is not uploaded yet: the same parts of its <paramref name="draft"/>.
    /// </summary>
    public string BuildSearchText(ModDraftStart draft, ShipIndex ships) =>
        BuildSearchText(draft.Name, draft.ShipIds, draft.Category, draft.SubCategory, draft.Description, draft.Authors, draft.Tags, draft.FilePaths, ships);

    /// <summary>
    /// Whether the search text contains every word of the query, in any order.
    /// An empty query matches everything.
    /// </summary>
    public bool Matches(string searchText, string query) =>
        SplitWords(query).All(word => Contains(searchText, word));

    private static string BuildSearchText(string name, IEnumerable<int> shipIds, string? category, string? subCategory, string? description, IEnumerable<string> authors, IEnumerable<string> tags, IEnumerable<string> filePaths, ShipIndex ships)
    {
        IEnumerable<string?> shipNameQuery =
            from ship in shipIds.Select(ships.FindShip).OfType<Ship>()
            from shipName in new[] { ship.EnglishName, ship.JapaneseName }
            select shipName;

        IEnumerable<string?> texts = new[] { name }
            .Concat(shipNameQuery)
            .Concat(new[] { category, subCategory, description })
            .Concat(authors)
            .Concat(tags)
            .Concat(filePaths.Select(Path.GetFileName));

        return string.Join(' ', texts.Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    private static string[] SplitWords(string query) =>
        query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool Contains(string text, string word) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, word, ForgivingComparison) >= 0;
}
