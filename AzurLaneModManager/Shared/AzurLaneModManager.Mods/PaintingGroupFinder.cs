using System.Text.RegularExpressions;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Mods;

/// <summary>
/// Finds the skin a painting bundle belongs to from its name, the same for the importer and the details page: the longest
/// painting key of the game's skins its base name (<see cref="BundleNameParser.GetBaseName"/>) starts with, whatever
/// part ending follows. Two keys of one ship with the same English name are one skin, such as a Dual-Form skin, grouped under the first
/// (<see cref="ShipIndex.FindFirstSkinWithSameName"/>). A number after a ship's own key is a new skin of that ship, which the
/// ships do not know yet; a name that starts with "npc" is the story version of the skin it names. A bundle that no ship
/// has is a story character's painting, named without its trailing number.
/// </summary>
public sealed partial class PaintingGroupFinder
{
    private const string StoryVersionPrefix = "npc";

    private readonly BundleNameParser _bundleNameParser;

    public PaintingGroupFinder(BundleNameParser bundleNameParser)
    {
        _bundleNameParser = bundleNameParser;
    }

    /// <summary>
    /// The group of the bundle <paramref name="bundleName"/>; its base name, without a ship, when
    /// <paramref name="ships"/> knows no ships.
    /// </summary>
    public PaintingGroup Find(string bundleName, ShipIndex ships)
    {
        string baseName = _bundleNameParser.GetBaseName(bundleName);
        if (ships.Ships.Count == 0)
            return new PaintingGroup(baseName, null);

        PaintingGroup? skin = FindSkin(baseName, ships);
        if (skin is null && baseName.StartsWith(StoryVersionPrefix, StringComparison.OrdinalIgnoreCase))
            skin = FindSkin(baseName[StoryVersionPrefix.Length..], ships);

        return skin ?? new PaintingGroup(TrailingNumberPattern().Replace(baseName, string.Empty), null);
    }

    /// <summary>
    /// The groups of the bundles <paramref name="bundleNames"/>, found together (<see cref="Find"/>), by bundle name: a
    /// bundle that no ship has, next to exactly one skin whose key starts with the same word, is that skin's ("mengmeng_pt"
    /// next to "mengmeng_tolove").
    /// </summary>
    public IReadOnlyDictionary<string, PaintingGroup> FindGroups(IEnumerable<string> bundleNames, ShipIndex ships)
    {
        IEnumerable<string> bundleNameQuery = bundleNames.Distinct(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, PaintingGroup> groups = bundleNameQuery.ToDictionary(bundleName => bundleName, bundleName => Find(bundleName, ships), StringComparer.OrdinalIgnoreCase);

        IEnumerable<IGrouping<string, PaintingGroup>> skinQuery =
            from paintingGroup in groups.Values
            where paintingGroup.ShipId is not null
            group paintingGroup by GetFirstWord(paintingGroup.Key);

        Dictionary<string, List<PaintingGroup>> skinsByFirstWord = skinQuery.ToDictionary(
            skins => skins.Key,
            skins => skins.DistinctBy(skin => skin.Key, StringComparer.OrdinalIgnoreCase).ToList(),
            StringComparer.OrdinalIgnoreCase);

        foreach (string bundleName in groups.Keys.ToList())
        {
            PaintingGroup paintingGroup = groups[bundleName];
            if (paintingGroup.ShipId is not null)
                continue;

            List<PaintingGroup>? skins = skinsByFirstWord.GetValueOrDefault(GetFirstWord(paintingGroup.Key));
            if (skins is not null && skins.Count == 1)
                groups[bundleName] = skins[0];
        }

        return groups;
    }

    // The longest painting key the base name is or starts with, followed by "_"; null when there is none.
    private static PaintingGroup? FindSkin(string baseName, ShipIndex ships)
    {
        for (int length = baseName.Length; length > 0; length = baseName.LastIndexOf('_', length - 1))
        {
            ShipSkin? skin = ships.FindSkin(baseName[..length]);
            if (skin is null)
                continue;

            Match newSkinNumber = NewSkinNumberPattern().Match(baseName[length..]);
            return skin.Kind == ShipSkinKind.Default && newSkinNumber.Success
                ? new PaintingGroup(baseName[..(length + newSkinNumber.Length)], skin.ShipId)
                : new PaintingGroup(ships.FindFirstSkinWithSameName(skin).PaintingKey, skin.ShipId);
        }

        return null;
    }

    private static string GetFirstWord(string key) =>
        key.Split('_', 2)[0];

    // "_5" after a ship's own key, alone or followed by a part ending, with or without its "_" ("_5_front", "_5f1").
    [GeneratedRegex(@"^_\d+(?=[_a-zA-Z]|$)")]
    private static partial Regex NewSkinNumberPattern();

    // The number of one of a story character's paintings ("lingyangzhe1_2").
    [GeneratedRegex(@"(?<=.)_\d+$")]
    private static partial Regex TrailingNumberPattern();
}
