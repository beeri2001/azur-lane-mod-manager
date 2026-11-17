using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// How a mod's ships and characters (<see cref="ModDetails.ShipOrCharacterIds"/>) are chosen, the same in the import review and on the details page: a skin is for
///  one ship and a character painting for one character (or a ship), so a choice for either replaces the one it has (<see cref="HoldsOne"/>); any other mod gains
///  each ship or character chosen for it, once.
/// A skin is offered ships only, any other mod ships and characters: those the search finds that the mod does not have yet.
/// </summary>
public sealed class ModShipOrCharacterChooser
{
    private readonly ShipAndCharacterService _shipAndCharacterService;

    public ModShipOrCharacterChooser(ShipAndCharacterService shipAndCharacterService)
    {
        _shipAndCharacterService = shipAndCharacterService;
    }

    /// <summary>
    /// Whether a mod of <paramref name="category"/> has one ship or character only, which a choice replaces: a skin or a character painting.
    /// </summary>
    public bool HoldsOne(string category) =>
        category is ModConstants.Categories.Skin or ModConstants.Categories.CharacterPainting;

    /// <summary>
    /// The ships or characters of a mod of <paramref name="category"/> with the ships or characters <paramref name="shipOrCharacterIds"/>, once
    ///  <paramref name="shipOrCharacterId"/> is chosen for it.
    /// </summary>
    public List<int> Choose(IReadOnlyList<int> shipOrCharacterIds, int shipOrCharacterId, string category)
    {
        if (HoldsOne(category))
            return [shipOrCharacterId];

        return shipOrCharacterIds.Contains(shipOrCharacterId) ? shipOrCharacterIds.ToList() : [.. shipOrCharacterIds, shipOrCharacterId];
    }

    /// <summary>
    /// The ids of at most <paramref name="count"/> of the app's ships and characters that the search finds for <paramref name="text"/>
    ///  (<see cref="ShipAndCharacterIndex.Search"/>), in its order, without the ids <paramref name="chosenIds"/>, and without characters for a skin; none before
    ///  anything is typed.
    /// </summary>
    public IReadOnlyList<int> FindChoices(string text, IReadOnlyCollection<int> chosenIds, string category, int count)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        bool shipsOnly = category == ModConstants.Categories.Skin;
        ShipAndCharacterIndex index = _shipAndCharacterService.Index;

        IEnumerable<int> query =
            from id in index.Search(text)
            where !chosenIds.Contains(id)
            where !shipsOnly || index.Ships.FindShip(id) is not null
            select id;

        return query.Take(count).ToList();
    }
}
