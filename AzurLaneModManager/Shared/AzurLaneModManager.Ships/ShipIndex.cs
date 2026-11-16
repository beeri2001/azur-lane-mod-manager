using AzurLaneModManager.Ships.Skins;

namespace AzurLaneModManager.Ships;

/// <summary>
/// One version of the game's ships, to look them up: a ship by its id, a skin by its painting key (and through it its ship).
/// It never changes; a new version of the ships is a new index.
/// </summary>
public sealed class ShipIndex
{
    private readonly Dictionary<int, Ship> _shipsById;
    private readonly Dictionary<string, ShipSkin> _skinsByPaintingKey;

    /// <summary>
    /// Every ship, ordered by id.
    /// </summary>
    public IReadOnlyList<Ship> Ships { get; }

    public ShipIndex(IEnumerable<Ship> ships)
    {
        IEnumerable<Ship> query =
            from ship in ships
            orderby ship.Id
            select ship;

        Ships = query.ToList();

        _shipsById = Ships.ToDictionary(ship => ship.Id);

        IEnumerable<ShipSkin> skinQuery =
            from ship in Ships
            from skin in ship.Skins
            select skin;

        _skinsByPaintingKey = skinQuery.ToDictionary(skin => skin.PaintingKey, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The ship with the game's id <paramref name="id"/>, or null when there is none.
    /// </summary>
    public Ship? FindShip(int id) =>
        _shipsById.GetValueOrDefault(id);

    /// <summary>
    /// The name of the ship with the game's id <paramref name="shipId"/>: its English name, or its Japanese name when it has no English one; null when there is no such
    ///  ship, or it has no name.
    /// </summary>
    public string? FindName(int shipId)
    {
        Ship? ship = FindShip(shipId);

        return ship?.EnglishName ?? ship?.JapaneseName;
    }

    /// <summary>
    /// The skin whose painting key is <paramref name="paintingKey"/> (letter case ignored), or null when there is none.
    /// </summary>
    public ShipSkin? FindSkin(string paintingKey) =>
        _skinsByPaintingKey.GetValueOrDefault(paintingKey);

    /// <summary>
    /// The skin the game's <see cref="ShipSkin.MainPaintingKey"/> of <paramref name="skin"/> names: the game lists some skins, such as a Dual-Form skin, twice, each
    ///  time with a painting key of its own.
    /// <paramref name="skin"/> itself when it is listed once, or is the main one.
    /// </summary>
    public ShipSkin FindMainSkin(ShipSkin skin) =>
        skin.MainPaintingKey is null ? skin : FindSkin(skin.MainPaintingKey) ?? skin;
}
