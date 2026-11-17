using System.Globalization;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Mods;

/// <summary>
/// Searching mods: broad (every text a mod has), and forgiving (case, accents and word order do not matter), but with no ranking: a mod either matches or it does not.
/// </summary>
public sealed class ModSearch
{
    private const CompareOptions ForgivingComparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    private readonly ShipAndCharacterService _shipAndCharacterService;

    public ModSearch(ShipAndCharacterService shipAndCharacterService)
    {
        _shipAndCharacterService = shipAndCharacterService;
    }

    /// <summary>
    /// The one text a mod is searched in: its name, the English and Japanese names of its ships or characters as the app knows them, its category,
    ///  subcategory, description, authors and the names of its files.
    /// The preview, the source link and the ids are left out: they are not something a user types.
    /// </summary>
    public string BuildSearchText(Mod mod) =>
        BuildSearchText(mod.Name, mod.ShipOrCharacterIds, mod.Category, mod.SubCategory, mod.Description, mod.Authors, mod.Files.Select(file => file.TargetPath));

    /// <summary>
    /// The same text for a mod that is not uploaded yet: the same parts of its <paramref name="draft"/>.
    /// </summary>
    public string BuildSearchText(ModDraftStart draft) =>
        BuildSearchText(draft.Name, draft.ShipOrCharacterIds, draft.Category, draft.SubCategory, draft.Description, draft.Authors, draft.FilePaths);

    /// <summary>
    /// Whether the search text contains every word of the query, in any order.
    /// An empty query matches everything.
    /// </summary>
    public bool Matches(string searchText, string query) =>
        SplitWords(query).All(word => Contains(searchText, word));

    private string BuildSearchText(string name, IEnumerable<int> shipOrCharacterIds, string? category, string? subCategory, string? description, IEnumerable<string> authors, IEnumerable<string> filePaths)
    {
        ShipAndCharacterIndex index = _shipAndCharacterService.Index;

        IEnumerable<string?> nameQuery =
            from shipOrCharacterId in shipOrCharacterIds
            let names = index.FindNames(shipOrCharacterId)
            where names is not null
            from shipOrCharacterName in new[] { names.EnglishName, names.JapaneseName }
            select shipOrCharacterName;

        IEnumerable<string?> texts = new[] { name }
            .Concat(nameQuery)
            .Concat(new[] { category, subCategory, description })
            .Concat(authors)
            .Concat(filePaths.Select(Path.GetFileName));

        return string.Join(' ', texts.Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    private static string[] SplitWords(string query) =>
        query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool Contains(string text, string word) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, word, ForgivingComparison) >= 0;
}
