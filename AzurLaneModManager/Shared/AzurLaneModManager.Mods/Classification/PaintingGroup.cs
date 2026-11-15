namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// The skin or character a painting bundle belongs to (<see cref="PaintingGroupFinder"/>): the bundles with the same key are one mod.
/// </summary>
public sealed class PaintingGroup
{
    /// <summary>
    /// The painting key of the skin; of a known character's main painting, or of its outfit; or the name of the character when neither the ships nor the characters
    ///  have the bundle.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The ship whose skin it is; null for a character, or when the ships are not known.
    /// </summary>
    public int? ShipId { get; }

    /// <summary>
    /// The known character whose painting or outfit it is (<see cref="AzurLaneModManager.Characters.CharacterIndex"/>); null otherwise.
    /// </summary>
    public int? CharacterId { get; }

    public PaintingGroup(string key, int? shipId, int? characterId)
    {
        Key = key;
        ShipId = shipId;
        CharacterId = characterId;
    }
}
