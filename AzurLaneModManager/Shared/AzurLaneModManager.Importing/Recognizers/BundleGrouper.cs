using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// Groups the bundles of a dump into one group per mod: a skin's bundles by the skin or character they belong to (<see cref="PaintingGroupFinder.FindGroups"/>),
///  any other bundle by its base name (<see cref="BundleNameParser.GetBaseName"/>), a thumbnail of the gallery with its picture
///  (<see cref="BundleNameParser.GetGalleryPictureName"/>).
/// <see cref="GetModName"/> gives the name of a group's mod.
/// </summary>
internal sealed class BundleGrouper
{
    private const string ShipAndSkinSeparator = " - ";
    private const string DefaultSkinName = "Default";

    private readonly BundleNameParser _bundleNameParser;
    private readonly PaintingGroupFinder _paintingGroupFinder;
    private readonly ShipAndCharacterService _shipAndCharacterService;

    public BundleGrouper(BundleNameParser bundleNameParser, PaintingGroupFinder paintingGroupFinder, ShipAndCharacterService shipAndCharacterService)
    {
        _bundleNameParser = bundleNameParser;
        _paintingGroupFinder = paintingGroupFinder;
        _shipAndCharacterService = shipAndCharacterService;
    }

    internal List<IGrouping<string, ProposedFile>> Group(IEnumerable<ProposedFile> bundles)
    {
        List<ProposedFile> bundleList = bundles.ToList();

        IEnumerable<string> skinBundleNameQuery =
            from bundle in bundleList
            where IsSkinBundle(bundle)
            select bundle.FileName;

        IReadOnlyDictionary<string, PaintingGroup> paintingGroups = _paintingGroupFinder.FindGroups(skinBundleNameQuery);

        IEnumerable<IGrouping<string, ProposedFile>> groupQuery =
            from bundle in bundleList
            group bundle by IsSkinBundle(bundle) ? paintingGroups[bundle.FileName].Key : GetBaseName(bundle);

        return groupQuery.ToList();
    }

    /// <summary>
    /// The name of the mod of <paramref name="group"/> (<see cref="Group"/>): its ship and skin, such as "Takao - School Romanza".
    /// A default skin is "Default" after its ship, such as "Takao - Default" (user, 2026-11-07).
    /// A retrofit's own name already says the ship and that it is the retrofit, so it is that name alone.
    /// A skin the ships know no name of, or do not know yet, keeps its code after its ship.
    /// A known character's paintings are its name alone, such as "Explorer"; its outfit is the outfit's name after it, as a skin's is.
    /// A group that is neither keeps its code.
    /// </summary>
    internal string GetModName(IGrouping<string, ProposedFile> group)
    {
        if (!group.Any(IsSkinBundle))
            return group.Key;

        ShipAndCharacterIndex index = _shipAndCharacterService.Index;
        PaintingGroup paintingGroup = _paintingGroupFinder.Find(group.Key);
        if (paintingGroup.CharacterId is not null)
            return GetCharacterModName(paintingGroup.CharacterId.Value, group.Key, index.Characters);

        int? shipId = paintingGroup.ShipId;
        string? shipName = shipId is null ? null : index.Ships.FindName(shipId.Value);
        if (shipName is null)
            return group.Key;

        ShipSkin? skin = index.Ships.FindSkin(group.Key);
        return skin is null
            ? $"{shipName}{ShipAndSkinSeparator}{group.Key}"
            : GetSkinModName(shipName, skin, group.Key);
    }

    /// <summary>
    /// The name a mod of each skin of the app's ships gets (<see cref="GetModName"/>), whether or not a dump holds it, and of each known
    ///  character's paintings and outfits.
    /// </summary>
    internal IEnumerable<string> GetSkinModNames()
    {
        ShipAndCharacterIndex index = _shipAndCharacterService.Index;

        IEnumerable<string> skinNameQuery =
            from ship in index.Ships.Ships
            let shipName = ship.EnglishName ?? ship.JapaneseName
            where shipName is not null
            from skin in ship.Skins
            select GetSkinModName(shipName!, skin, skin.PaintingKey);

        IEnumerable<string> characterNameQuery =
            from character in index.Characters.Characters
            from key in character.Outfits.Select(outfit => outfit.PaintingKey).Prepend(character.MainPaintingKey)
            select GetCharacterModName(character.Id, key, index.Characters);

        return skinNameQuery.Concat(characterNameQuery);
    }

    /// <summary>
    /// The stray files among these <paramref name="groups"/> (<see cref="Group"/>): when all of them are skins and at least one has a painting texture, the bundles of
    ///  those that only hold painting files without one, which do not work in the game on their own and which that mod's directory holds by mistake.
    /// A skin with a bundle outside the painting directory, such as a painting face or a dock card, works on its own and is no stray (user, 2026-12-01).
    /// Empty otherwise.
    /// </summary>
    internal IReadOnlyList<ProposedFile> FindFilesOfOtherSkins(IReadOnlyList<IGrouping<string, ProposedFile>> groups)
    {
        IEnumerable<ProposedFile> placedBundleQuery =
            from placedGroup in groups
            from bundle in placedGroup
            where bundle.GameDirectory is not null
            select bundle;

        if (!placedBundleQuery.All(IsSkinBundle))
            return [];

        if (!groups.Any(skin => skin.Any(IsPaintingTexture)))
            return [];

        IEnumerable<ProposedFile> strayFileQuery =
            from skin in groups
            where !skin.Any(IsPaintingTexture)
            where skin.All(IsPaintingFile)
            from bundle in skin
            where bundle.GameDirectory is not null
            select bundle;

        return strayFileQuery.ToList();
    }

    // A layer of a painting other than its background, or a bundle of the Live2D, Spine painting or "paintings" directory; the other bundles of a skin only lay out or
    //  go with these.
    // A plain layer may be a background too, which its name does not say.
    private bool IsPaintingTexture(ProposedFile bundle) =>
        bundle.GameDirectory is AzurLaneFileConstants.BundleDirectories.Live2D or AzurLaneFileConstants.BundleDirectories.SpinePainting or AzurLaneFileConstants.BundleDirectories.Paintings
        || (bundle.GameDirectory == AzurLaneFileConstants.BundleDirectories.Painting
            && bundle.FileName.EndsWith(ImportingConstants.PaintingBundleSuffixes.Layer, StringComparison.OrdinalIgnoreCase)
            && !_bundleNameParser.IsBackgroundLayer(bundle.FileName));

    // A file of the painting directory, or one placed nowhere, which follows its skin's bundles.
    private static bool IsPaintingFile(ProposedFile file) =>
        file.GameDirectory is null or AzurLaneFileConstants.BundleDirectories.Painting;

    private static bool IsSkinBundle(ProposedFile bundle) =>
        bundle.GameDirectory is not null && ModCategoryRules.GetCategory(bundle) == ModConstants.Categories.Skin;

    // The base name of a bundle that is no skin's; a thumbnail of the gallery ("bg_17_t") has its picture's ("bg_17").
    private string GetBaseName(ProposedFile bundle)
    {
        string name = bundle.GameDirectory == AzurLaneFileConstants.BundleDirectories.Gallery ? _bundleNameParser.GetGalleryPictureName(bundle.FileName) : bundle.FileName;
        return _bundleNameParser.GetBaseName(name);
    }

    // The character's name, with the outfit's name (or key, when it has none) after it for an outfit; the key alone when the character has no name.
    private static string GetCharacterModName(int characterId, string key, CharacterIndex characters)
    {
        string? characterName = characters.FindName(characterId);
        if (characterName is null)
            return key;

        CharacterOutfit? outfit = characters.FindOutfit(key);
        if (outfit is null)
            return characterName;

        return $"{characterName}{ShipAndSkinSeparator}{outfit.EnglishName ?? outfit.JapaneseName ?? key}";
    }

    // A skin without a name keeps its key after its ship's name.
    private static string GetSkinModName(string shipName, ShipSkin skin, string key)
    {
        if (skin.Kind == ShipSkinKind.Default)
            return $"{shipName}{ShipAndSkinSeparator}{DefaultSkinName}";

        string? skinName = skin.EnglishName ?? skin.JapaneseName;
        if (skinName is null)
            return $"{shipName}{ShipAndSkinSeparator}{key}";

        return skin.Kind == ShipSkinKind.Retrofit
            ? skinName
            : $"{shipName}{ShipAndSkinSeparator}{skinName}";
    }
}
