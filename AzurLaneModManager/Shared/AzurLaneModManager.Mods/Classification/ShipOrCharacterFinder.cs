using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// Finds a skin's ship, or a character painting's character, from its bundles' names, the same for the importer and the details page: each bundle belongs to a
///  skin of one of the game's ships or to a new skin of one, or to a painting or outfit of a character that is not a ship, as <see cref="PaintingGroupFinder"/> finds it.
/// </summary>
public sealed class ShipOrCharacterFinder
{
    private readonly PaintingGroupFinder _paintingGroupFinder;
    private readonly ShipAndCharacterService _shipAndCharacterService;

    public ShipOrCharacterFinder(PaintingGroupFinder paintingGroupFinder, ShipAndCharacterService shipAndCharacterService)
    {
        _paintingGroupFinder = paintingGroupFinder;
        _shipAndCharacterService = shipAndCharacterService;
    }

    /// <summary>
    /// The ship of a skin with the bundles <paramref name="bundleNames"/>, as a list of one id, when every bundle that belongs to a ship's skin in
    ///  the app's ships belongs to the same ship; an empty list otherwise.
    /// </summary>
    public List<int> FindShipIds(IEnumerable<string> bundleNames)
    {
        IEnumerable<int?> query =
            from bundleName in bundleNames
            select _paintingGroupFinder.Find(bundleName).ShipId;

        List<int> shipIds = query.OfType<int>().Distinct().ToList();

        return shipIds.Count == 1 ? shipIds : [];
    }

    /// <summary>
    /// The character of a character painting with the bundles <paramref name="bundleNames"/>, as a list of one id, when every bundle that belongs to a known
    ///  character's painting or outfit belongs to the same character; an empty list otherwise.
    /// </summary>
    public List<int> FindCharacterIds(IEnumerable<string> bundleNames)
    {
        IEnumerable<int?> query =
            from bundleName in bundleNames
            select _paintingGroupFinder.Find(bundleName).CharacterId;

        List<int> characterIds = query.OfType<int>().Distinct().ToList();

        return characterIds.Count == 1 ? characterIds : [];
    }

    /// <summary>
    /// Whether none of the bundles <paramref name="bundleNames"/> belongs to a skin of one of the app's ships, or to a new skin of one, while the app knows any ship:
    ///  the painting is of a character that is not a ship (a known one, <see cref="FindCharacterIds"/>, or not), or of a ship newer than the app's ships.
    /// </summary>
    public bool NamesNoKnownSkin(IEnumerable<string> bundleNames) =>
        _shipAndCharacterService.Index.Ships.Ships.Count > 0 && bundleNames.All(bundleName => _paintingGroupFinder.Find(bundleName).ShipId is null);
}
