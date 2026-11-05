using System.Globalization;

namespace AzurLaneModManager.Ships;

/// <summary>
/// One version of the game's ships, to look them up: a ship by its id, a skin by its painting key (and through it its
/// ship), and ships by name. It never changes; a new version of the ships is a new index.
/// </summary>
public sealed class ShipIndex
{
    // Case, accents, kana type and full or half width do not matter, as a user types a name.
    private const CompareOptions ForgivingComparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

    private static readonly CompareInfo Comparer = CultureInfo.InvariantCulture.CompareInfo;

    private readonly Dictionary<int, Ship> _shipsById;
    private readonly Dictionary<string, ShipSkin> _skinsByPaintingKey;

    /// <summary>
    /// Every ship, ordered by id.
    /// </summary>
    public IReadOnlyList<Ship> Ships { get; }

    public ShipIndex(IEnumerable<Ship> ships)
    {
        Ships = ships.OrderBy(ship => ship.Id).ToList();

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
    /// The name of the ship with the game's id <paramref name="shipId"/>: its English name, or its Japanese name when it has
    /// no English one; null when there is no such ship, or it has no name.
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
    /// The first, by id, of the skins of <paramref name="skin"/>'s ship with its English name: the game lists some skins,
    /// such as a Dual-Form skin, twice, each time with a painting key of its own. <paramref name="skin"/> itself when it has no English name.
    /// </summary>
    public ShipSkin FindFirstSkinWithSameName(ShipSkin skin)
    {
        if (skin.EnglishName is null)
            return skin;

        IEnumerable<ShipSkin> query =
            from otherSkin in _shipsById[skin.ShipId].Skins
            where otherSkin.EnglishName == skin.EnglishName
            orderby otherSkin.Id
            select otherSkin;

        return query.First();
    }

    /// <summary>
    /// The ships whose English or Japanese name contains every word of <paramref name="text"/>, in any order, with case,
    /// accents, kana type and width ignored: first those with a name that starts with the whole text, then the others,
    /// each by id. An empty text finds every ship.
    /// </summary>
    public IReadOnlyList<Ship> Search(string text)
    {
        string trimmedText = text.Trim();
        string[] words = trimmedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        IEnumerable<Ship> query =
            from ship in Ships
            let names = GetNames(ship)
            where words.All(word => names.Any(name => Comparer.IndexOf(name, word, ForgivingComparison) >= 0))
            orderby names.Any(name => Comparer.IsPrefix(name, trimmedText, ForgivingComparison)) descending, ship.Id
            select ship;

        return query.ToList();
    }

    private static string[] GetNames(Ship ship) =>
        new[] { ship.EnglishName, ship.JapaneseName }.OfType<string>().ToArray();
}
