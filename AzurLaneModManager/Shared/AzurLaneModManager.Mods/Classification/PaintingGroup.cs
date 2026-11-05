namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// The skin or story character a painting bundle belongs to (<see cref="PaintingGroupFinder"/>): the bundles with the
/// same key are one mod.
/// </summary>
public sealed class PaintingGroup
{
    /// <summary>
    /// The painting key of the skin, or the name of the story character when no ship has the bundle.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The ship whose skin it is; null for a story character, or when the ships are not known.
    /// </summary>
    public int? ShipId { get; }

    public PaintingGroup(string key, int? shipId)
    {
        Key = key;
        ShipId = shipId;
    }
}
