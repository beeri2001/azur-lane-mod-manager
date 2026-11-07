using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// Groups the bundles of a dump into one group per mod: a skin's bundles by the skin or story character they belong to
///  (<see cref="PaintingGroupFinder.FindGroups"/>), any other bundle by its base name
/// (<see cref="BundleNameParser.GetBaseName"/>).
/// <see cref="GetModName"/> gives the name of a group's mod.
/// </summary>
internal sealed class BundleGrouper
{
    private const string ShipAndSkinSeparator = " - ";
    private const string DefaultSkinName = "Default";

    private readonly BundleNameParser _bundleNameParser;
    private readonly PaintingGroupFinder _paintingGroupFinder;

    internal BundleGrouper(BundleNameParser bundleNameParser, PaintingGroupFinder paintingGroupFinder)
    {
        _bundleNameParser = bundleNameParser;
        _paintingGroupFinder = paintingGroupFinder;
    }

    internal List<IGrouping<string, ProposedFile>> Group(IEnumerable<ProposedFile> bundles, ShipIndex ships)
    {
        List<ProposedFile> bundleList = bundles.ToList();

        IEnumerable<string> skinBundleNameQuery =
            from bundle in bundleList
            where IsSkinBundle(bundle)
            select bundle.FileName;

        IReadOnlyDictionary<string, PaintingGroup> paintingGroups = _paintingGroupFinder.FindGroups(skinBundleNameQuery, ships);

        IEnumerable<IGrouping<string, ProposedFile>> groupQuery =
            from bundle in bundleList
            group bundle by IsSkinBundle(bundle) ? paintingGroups[bundle.FileName].Key : _bundleNameParser.GetBaseName(bundle.FileName);

        return groupQuery.ToList();
    }

    /// <summary>
    /// The name of the mod of <paramref name="group"/> (<see cref="Group"/>): its ship and skin, such as "Takao - School Romanza".
    /// A default skin is "Default" after its ship, such as "Takao - Default" (user, 2026-11-07).
    /// A retrofit's own name already says the ship and that it is the retrofit, so it is that name alone.
    /// A skin the ships know no name of, or do not know yet, keeps its code after its ship.
    /// A group that is no known ship's skin keeps its code.
    /// </summary>
    internal string GetModName(IGrouping<string, ProposedFile> group, ShipIndex ships)
    {
        if (!group.Any(IsSkinBundle))
            return group.Key;

        int? shipId = _paintingGroupFinder.Find(group.Key, ships).ShipId;
        string? shipName = shipId is null ? null : ships.FindName(shipId.Value);
        if (shipName is null)
            return group.Key;

        ShipSkin? skin = ships.FindSkin(group.Key);
        return skin is null
            ? $"{shipName}{ShipAndSkinSeparator}{group.Key}"
            : GetSkinModName(shipName, skin, group.Key);
    }

    /// <summary>
    /// The name a mod of each skin of the <paramref name="ships"/> gets (<see cref="GetModName"/>), whether or not a dump holds it.
    /// </summary>
    internal IEnumerable<string> GetSkinModNames(ShipIndex ships) =>
        from ship in ships.Ships
        let shipName = ship.EnglishName ?? ship.JapaneseName
        where shipName is not null
        from skin in ship.Skins
        select GetSkinModName(shipName!, skin, skin.PaintingKey);

    /// <summary>
    /// The stray files among these <paramref name="groups"/> (<see cref="Group"/>): when all of them are skins and at least one has a painting texture, the bundles of
    ///  those without one, which that mod's directory holds by mistake.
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

    private static bool IsSkinBundle(ProposedFile bundle) =>
        bundle.GameDirectory is not null && ModCategoryRules.GetCategory(bundle) == ModConstants.Categories.Skin;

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
