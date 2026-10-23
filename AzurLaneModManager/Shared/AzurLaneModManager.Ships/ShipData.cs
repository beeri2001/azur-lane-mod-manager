namespace AzurLaneModManager.Ships;

/// <summary>
/// One version of the game's ships and their skins, as the ship data file holds it (read by <see cref="ShipDataReader"/>)
/// and the Api serves it.
/// </summary>
public class ShipData
{
    /// <summary>
    /// Which version of the data this is: a new one whenever the ships or their skins change.
    /// </summary>
    public string Version { get; set; } = string.Empty;

    public List<Ship> Ships { get; set; } = [];
}
