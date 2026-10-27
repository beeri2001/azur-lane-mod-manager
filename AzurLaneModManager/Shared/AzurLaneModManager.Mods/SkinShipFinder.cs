using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Mods;

/// <summary>
/// Finds a skin's ship from its bundles' names, the same for the importer and the details page: a bundle's base name
/// (<see cref="BundleNameParser.GetBaseName"/>) is the painting key of one of the game's skins, and so names that skin's
/// ship.
/// </summary>
public sealed class SkinShipFinder
{
    private readonly BundleNameParser _bundleNameParser;

    public SkinShipFinder(BundleNameParser bundleNameParser)
    {
        _bundleNameParser = bundleNameParser;
    }

    /// <summary>
    /// The ship of a skin with the bundles <paramref name="bundleNames"/>, as a list of one id, when every bundle that
    /// names a skin <paramref name="ships"/> knows names the same ship; an empty list otherwise.
    /// </summary>
    public List<int> FindShipIds(IEnumerable<string> bundleNames, ShipIndex ships)
    {
        IEnumerable<int> query =
            from bundleName in bundleNames
            let skin = ships.FindSkin(_bundleNameParser.GetBaseName(bundleName))
            where skin is not null
            select skin.ShipId;

        List<int> shipIds = query.Distinct().ToList();

        return shipIds.Count == 1 ? shipIds : [];
    }
}
