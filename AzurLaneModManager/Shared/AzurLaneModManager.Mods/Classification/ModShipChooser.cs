using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// How a mod's ships (<see cref="ModMetadata.ShipIds"/>) are chosen, the same in the import review and on the details
/// page: a skin is for one ship, so a ship chosen for it replaces the one it has; any other mod gains each ship chosen for
/// it, once. The ships offered are those the search finds that the mod does not have yet.
/// </summary>
public sealed class ModShipChooser
{
    /// <summary>
    /// The ships of a mod of <paramref name="category"/> with the ships <paramref name="shipIds"/>, once
    /// <paramref name="shipId"/> is chosen for it.
    /// </summary>
    public List<int> Choose(IReadOnlyList<int> shipIds, int shipId, string category)
    {
        if (category == ModConstants.Categories.Skin)
            return [shipId];

        return shipIds.Contains(shipId) ? shipIds.ToList() : [.. shipIds, shipId];
    }

    /// <summary>
    /// At most <paramref name="count"/> of the ships <paramref name="ships"/> finds for <paramref name="text"/>
    /// (<see cref="ShipIndex.Search"/>), in its order, without the ships <paramref name="chosenShipIds"/>; none before
    /// anything is typed.
    /// </summary>
    public IReadOnlyList<Ship> FindChoices(ShipIndex ships, string text, IReadOnlyCollection<int> chosenShipIds, int count)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        IEnumerable<Ship> query =
            from ship in ships.Search(text)
            where !chosenShipIds.Contains(ship.Id)
            select ship;

        return query.Take(count).ToList();
    }
}
