using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// Groups the bundles of a dump into one group per mod, each keyed by the name its mod gets: a skin's bundles by the skin
/// or story character they belong to (<see cref="PaintingGroupFinder.FindGroups"/>), any other bundle by its base name
/// (<see cref="BundleNameParser.GetBaseName"/>).
/// </summary>
internal sealed class BundleGrouper
{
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
    /// The stray files among these <paramref name="groups"/> (<see cref="Group"/>): when all of them are skins and only one
    /// has a character texture, the bundles of the others, which that mod's directory holds by mistake. Empty otherwise.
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

        IEnumerable<IGrouping<string, ProposedFile>> skinWithTextureQuery =
            from skin in groups
            where skin.Any(IsCharacterTexture)
            select skin;

        List<IGrouping<string, ProposedFile>> skinsWithTexture = skinWithTextureQuery.ToList();
        if (skinsWithTexture.Count != 1)
            return [];

        IEnumerable<ProposedFile> strayFileQuery =
            from bundle in placedBundleQuery
            where !skinsWithTexture[0].Contains(bundle)
            select bundle;

        return strayFileQuery.ToList();
    }

    // A painting's texture, or a bundle of the Live2D, Spine painting or "paintings" directory; the other bundles of a skin
    // only lay out or go with these.
    private static bool IsCharacterTexture(ProposedFile bundle) =>
        bundle.GameDirectory is AzurLaneFileConstants.BundleDirectories.Live2D or AzurLaneFileConstants.BundleDirectories.SpinePainting or AzurLaneFileConstants.BundleDirectories.Paintings
        || (bundle.GameDirectory == AzurLaneFileConstants.BundleDirectories.Painting
            && bundle.FileName.EndsWith(ImportingConstants.PaintingBundleSuffixes.Layer, StringComparison.OrdinalIgnoreCase));

    private static bool IsSkinBundle(ProposedFile bundle) =>
        bundle.GameDirectory is not null && ModCategoryRules.GetCategory(bundle) == ModConstants.Categories.Skin;
}
