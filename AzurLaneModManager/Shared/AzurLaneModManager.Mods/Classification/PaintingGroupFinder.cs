using System.Text.RegularExpressions;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.Ships;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// Finds the skin a painting bundle belongs to from its name, the same for the importer and the details page: the longest painting key of the game's skins its base
///  name (<see cref="BundleNameParser.GetBaseName"/>) starts with, whatever part ending follows.
/// Two keys the game links are one skin, such as a Dual-Form skin, grouped under its main key (<see cref="ShipIndex.FindMainSkin"/>).
/// A number after a ship's own key is a new skin of that ship, which the ships do not know yet; a name that starts with "npc" is the story version of the skin it names.
/// A bundle that no ship has is a character's painting: every painting of a known character is one group, under the character's main painting
///  (<see cref="Character.MainPaintingKey"/>), as the game links them all to it, and each of its outfits a group of its own, as a ship's skin is.
/// A painting of a character that is not known is named without its trailing number.
/// </summary>
public sealed partial class PaintingGroupFinder
{
    private const string StoryVersionPrefix = "npc";

    private readonly BundleNameParser _bundleNameParser;
    private readonly ShipAndCharacterService _shipAndCharacterService;

    public PaintingGroupFinder(BundleNameParser bundleNameParser, ShipAndCharacterService shipAndCharacterService)
    {
        _bundleNameParser = bundleNameParser;
        _shipAndCharacterService = shipAndCharacterService;
    }

    /// <summary>
    /// The group of the bundle <paramref name="bundleName"/>; its base name, without a ship or character, when the app knows no ships.
    /// </summary>
    public PaintingGroup Find(string bundleName) =>
        Find(bundleName, _shipAndCharacterService.Index);

    /// <summary>
    /// The groups of the bundles <paramref name="bundleNames"/>, found together (<see cref="Find(string)"/>), by bundle name: a bundle that neither a ship nor a known
    ///  character has, next to exactly one skin whose key starts with the same word, is that skin's ("mengmeng_pt" next to "mengmeng_tolove").
    /// </summary>
    public IReadOnlyDictionary<string, PaintingGroup> FindGroups(IEnumerable<string> bundleNames)
    {
        // One index for all the bundles, so a change of the ships halfway does not split them over two versions.
        ShipAndCharacterIndex index = _shipAndCharacterService.Index;
        IEnumerable<string> bundleNameQuery = bundleNames.Distinct(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, PaintingGroup> groups = bundleNameQuery.ToDictionary(bundleName => bundleName, bundleName => Find(bundleName, index), StringComparer.OrdinalIgnoreCase);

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
            if (paintingGroup.ShipId is not null || paintingGroup.CharacterId is not null)
                continue;

            List<PaintingGroup>? skins = skinsByFirstWord.GetValueOrDefault(GetFirstWord(paintingGroup.Key));
            if (skins is not null && skins.Count == 1)
                groups[bundleName] = skins[0];
        }

        return groups;
    }

    private PaintingGroup Find(string bundleName, ShipAndCharacterIndex index)
    {
        string baseName = _bundleNameParser.GetBaseName(bundleName);
        if (index.Ships.Ships.Count == 0)
            return new PaintingGroup(baseName, null, null);

        string? storyVersionOf = baseName.StartsWith(StoryVersionPrefix, StringComparison.OrdinalIgnoreCase) ? baseName[StoryVersionPrefix.Length..] : null;

        return FindSkin(baseName, index.Ships)
            ?? (storyVersionOf is null ? null : FindSkin(storyVersionOf, index.Ships))
            ?? FindCharacterPainting(baseName, index.Characters)
            ?? (storyVersionOf is null ? null : FindCharacterPainting(storyVersionOf, index.Characters))
            ?? new PaintingGroup(TrailingNumberPattern().Replace(baseName, string.Empty), null, null);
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
                ? new PaintingGroup(baseName[..(length + newSkinNumber.Length)], skin.ShipId, null)
                : new PaintingGroup(ships.FindMainSkin(skin).PaintingKey, skin.ShipId, null);
        }

        return null;
    }

    // The longest painting key of a character's painting or outfit the base name is or starts with, followed by "_": a painting goes by its character's main
    //  painting, an outfit by its own key; null when there is none.
    private static PaintingGroup? FindCharacterPainting(string baseName, CharacterIndex characters)
    {
        for (int length = baseName.Length; length > 0; length = baseName.LastIndexOf('_', length - 1))
        {
            string key = baseName[..length];

            CharacterOutfit? outfit = characters.FindOutfit(key);
            if (outfit is not null)
                return new PaintingGroup(outfit.PaintingKey, null, outfit.CharacterId);

            CharacterPainting? painting = characters.FindPainting(key);
            Character? character = painting is null ? null : characters.FindCharacter(painting.CharacterId);
            if (character is not null)
                return new PaintingGroup(character.MainPaintingKey, null, character.Id);
        }

        return null;
    }

    private static string GetFirstWord(string key) =>
        key.Split('_', 2)[0];

    // "_5" after a ship's own key, alone or followed by a part ending, with or without its "_" ("_5_front", "_5f1").
    [GeneratedRegex(@"^_\d+(?=[_a-zA-Z]|$)")]
    private static partial Regex NewSkinNumberPattern();

    // The number of one of a character's paintings ("lingyangzhe1_2").
    [GeneratedRegex(@"(?<=.)_\d+$")]
    private static partial Regex TrailingNumberPattern();
}
