using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// Finds a skin's ship from its bundles' names, the same for the importer and the details page: each bundle belongs to
/// a skin of one of the game's ships, or to a new skin of one, as <see cref="PaintingGroupFinder"/> finds it.
/// </summary>
public sealed class SkinShipFinder
{
    private readonly PaintingGroupFinder _paintingGroupFinder;

    public SkinShipFinder(PaintingGroupFinder paintingGroupFinder)
    {
        _paintingGroupFinder = paintingGroupFinder;
    }

    /// <summary>
    /// The ship of a skin with the bundles <paramref name="bundleNames"/>, as a list of one id, when every bundle that
    /// belongs to a ship's skin in <paramref name="ships"/> belongs to the same ship; an empty list otherwise.
    /// </summary>
    public List<int> FindShipIds(IEnumerable<string> bundleNames, ShipIndex ships)
    {
        IEnumerable<int?> query =
            from bundleName in bundleNames
            select _paintingGroupFinder.Find(bundleName, ships).ShipId;

        List<int> shipIds = query.OfType<int>().Distinct().ToList();

        return shipIds.Count == 1 ? shipIds : [];
    }

    /// <summary>
    /// Whether none of the bundles <paramref name="bundleNames"/> belongs to a skin of a ship in <paramref name="ships"/>,
    /// or to a new skin of one, while <paramref name="ships"/> knows any ship: the painting is of a character that is no
    /// ship, or of a ship newer than <paramref name="ships"/>.
    /// </summary>
    public bool NamesNoKnownSkin(IEnumerable<string> bundleNames, ShipIndex ships) =>
        ships.Ships.Count > 0 && bundleNames.All(bundleName => _paintingGroupFinder.Find(bundleName, ships).ShipId is null);
}
