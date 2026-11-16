using AzurLaneModManager.Ships.Skins;

namespace AzurLaneModManager.Ships;

/// <summary>
/// One of the game's ships, as reference data.
/// A variant such as Amagi (CV) is a ship of its own; a retrofit is one of the ship's skins (<see cref="ShipSkinKind.Retrofit"/>).
/// </summary>
public class Ship
{
    /// <summary>
    /// The game's own id for the ship (its ship group), such as 30311 for Takao.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The name on the English server, when the ship is there.
    /// </summary>
    public string? EnglishName { get; set; }

    /// <summary>
    /// The name on the Japanese server, when the ship is there.
    /// </summary>
    public string? JapaneseName { get; set; }

    public List<ShipSkin> Skins { get; set; } = [];
}
