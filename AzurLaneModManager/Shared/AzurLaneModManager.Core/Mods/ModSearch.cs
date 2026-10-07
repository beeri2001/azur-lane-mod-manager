using System.Globalization;

namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// Searching mods: broad (every text a mod has), and forgiving (case, accents and word order do not matter), but with no
/// ranking: a mod either matches or it does not.
/// </summary>
public static class ModSearch
{
    private const CompareOptions ForgivingComparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>
    /// The one text a mod is searched in: its name, ship, category, subcategory, description, authors, tags and the names
    /// of its files. The preview, the source link and the ids are left out: they are not something a user types.
    /// </summary>
    public static string BuildSearchText(Mod mod)
    {
        IEnumerable<string?> texts = new[] { mod.Name, mod.CharacterOrShip, mod.Category, mod.SubCategory, mod.Description }
            .Concat(mod.Authors)
            .Concat(mod.Tags)
            .Concat(mod.Files.Select(file => Path.GetFileName(file.TargetPath)));

        return string.Join(' ', texts.Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    /// <summary>
    /// Whether the search text contains every word of the query, in any order. An empty query matches everything.
    /// </summary>
    public static bool Matches(string searchText, string query) =>
        SplitWords(query).All(word => Contains(searchText, word));

    private static string[] SplitWords(string query) =>
        query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool Contains(string text, string word) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, word, ForgivingComparison) >= 0;
}
