namespace AzurLaneModManager.Ships.Skins;

/// <summary>
/// One look of a ship.
/// The ship's default look is a skin too (<see cref="ShipSkinKind.Default"/>).
/// </summary>
public class ShipSkin
{
    /// <summary>
    /// The game's own id for the skin, such as 303114 for Takao's "School Romanza".
    /// </summary>
    public int Id { get; set; }

    public int ShipId { get; set; }

    /// <summary>
    /// The name the game's bundles use for this skin, such as "gaoxiong_4"; unique over all skins.
    /// A bundle of the skin is named after it, with endings for its parts.
    /// </summary>
    public string PaintingKey { get; set; } = string.Empty;

    public ShipSkinKind Kind { get; set; }

    /// <summary>
    /// The name on the English server, when the skin is there.
    /// </summary>
    public string? EnglishName { get; set; }

    /// <summary>
    /// The name on the Japanese server, when the skin is there.
    /// </summary>
    public string? JapaneseName { get; set; }

    /// <summary>
    /// What the game says the skin has.
    /// </summary>
    public List<ShipSkinFeature> Features { get; set; } = [];

    /// <summary>
    /// The painting key this skin belongs to when the game lists one skin under two keys, such as a Dual-Form skin, and this is not the main one; null otherwise.
    /// </summary>
    public string? MainPaintingKey { get; set; }

    /// <summary>
    /// Whether the game lists a placement for a Spine painting of this skin.
    /// The game only gives <see cref="Features"/> to skins it sells, so for a default or retrofit skin this is the sign of a Spine painting, not proof of one: a few
    ///  have this without one, and so do a few other skins.
    /// </summary>
    public bool HasSpineOffset { get; set; }
}
