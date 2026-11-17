using System.Text.RegularExpressions;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Recognizers;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Readers;

/// <summary>
/// Finds the images of the mods split off a merged dump among the images in its directory, by their names (user, 2026-11-06).
/// Names are compared on their letters and digits only, ignoring case.
/// An image's name is compared with the names and keys of the split mods, and with the names every skin of the game gets as a mod
///  (<see cref="BundleGrouper.GetSkinModNames"/>, a known character's and its outfits' too) and their painting keys: the longest of them it starts with decides.
/// Packs name a skin's image after either ("Vicksburg Default.png", "u31_2.png").
/// The image belongs to the split mod of that name, as long as all that follows the name is "Default", a number and a "p" (of a small copy), each optional.
/// So a name is compared without the "Default" it ends with: a default skin's mod ("Vicksburg - Default") goes by its ship's name too ("Vicksburg.png").
/// It belongs to none when the name is that of a skin the dump does not hold, or one several split mods share, or when another word follows it: packs often name a skin's
///  image after a word of their own ("Summer", "Bunny"), which says nothing of which skin it is.
/// The caller chooses the preview among the images of one mod.
/// </summary>
internal sealed class SplitModImageMatcher
{
    private const string DefaultWord = "default";

    private static readonly Regex RestOfImageNamePattern = new Regex($"^({DefaultWord})?[0-9]*p?$", RegexOptions.CultureInvariant);

    private readonly BundleGrouper _bundleGrouper;
    private readonly ShipAndCharacterService _shipAndCharacterService;

    internal SplitModImageMatcher(BundleGrouper bundleGrouper, ShipAndCharacterService shipAndCharacterService)
    {
        _bundleGrouper = bundleGrouper;
        _shipAndCharacterService = shipAndCharacterService;
    }

    /// <summary>
    /// The images in <paramref name="directory"/> of each split mod that has any, by the mod's key; <paramref name="namesByKey"/> holds the split mods' names.
    /// </summary>
    internal IReadOnlyDictionary<string, List<ScannedFile>> Match(ScannedDirectory directory, IReadOnlyDictionary<string, string> namesByKey)
    {
        ShipAndCharacterIndex index = _shipAndCharacterService.Index;

        // The keys of the split mods by their compared names: a split mod goes by its name and by its key.
        IEnumerable<IGrouping<string, string>> splitModQuery =
            from splitMod in namesByKey
            from name in new[] { splitMod.Value, splitMod.Key }
            let comparedName = GetComparedModName(name)
            where comparedName.Length > 0
            group splitMod.Key by comparedName;

        Dictionary<string, List<string>> keysByName = splitModQuery.ToDictionary(keys => keys.Key, keys => keys.Distinct().ToList());

        IEnumerable<string> skinKeyQuery =
            from ship in index.Ships.Ships
            from skin in ship.Skins
            select skin.PaintingKey;

        IEnumerable<string> characterKeyQuery =
            from character in index.Characters.Characters
            from key in character.Outfits.Select(outfit => outfit.PaintingKey).Prepend(character.MainPaintingKey)
            select key;

        IEnumerable<string> paintingKeyQuery = skinKeyQuery.Concat(characterKeyQuery);

        IEnumerable<string> knownNameQuery =
            from name in _bundleGrouper.GetSkinModNames().Concat(paintingKeyQuery)
            let comparedName = GetComparedModName(name)
            where comparedName.Length > 0
            select comparedName;

        HashSet<string> knownNames = knownNameQuery.ToHashSet();
        knownNames.UnionWith(keysByName.Keys);

        IEnumerable<(string Key, ScannedFile Image)> imageQuery =
            from file in directory.Files
            where file.Kind == FileKind.Image
            let key = FindKey(file, knownNames, keysByName)
            where key is not null
            select (Key: key!, Image: file);

        IEnumerable<IGrouping<string, ScannedFile>> keyImageQuery =
            from image in imageQuery
            group image.Image by image.Key;

        return keyImageQuery.ToDictionary(images => images.Key, images => images.ToList());
    }

    // The key of the split mod the image belongs to, or null when it belongs to none.
    private static string? FindKey(ScannedFile image, IReadOnlySet<string> knownNames, IReadOnlyDictionary<string, List<string>> keysByName)
    {
        string imageName = GetComparedName(Path.GetFileNameWithoutExtension(image.Name));

        IEnumerable<string> nameQuery =
            from name in knownNames
            where imageName.StartsWith(name, StringComparison.Ordinal)
            orderby name.Length descending
            select name;

        string? longestName = nameQuery.FirstOrDefault();
        if (longestName is null || !RestOfImageNamePattern.IsMatch(imageName[longestName.Length..]) || !keysByName.TryGetValue(longestName, out List<string>? keys))
            return null;

        return keys.Count == 1 ? keys[0] : null;
    }

    // A mod's name or key as compared, without the "Default" an image's name may have after it anyway.
    private static string GetComparedModName(string name)
    {
        string comparedName = GetComparedName(name);

        return comparedName.EndsWith(DefaultWord, StringComparison.Ordinal) ? comparedName[..^DefaultWord.Length] : comparedName;
    }

    private static string GetComparedName(string name) =>
        string.Concat(from character in name where char.IsLetterOrDigit(character) select char.ToLowerInvariant(character));
}
