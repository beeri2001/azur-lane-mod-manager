using AzurLaneModManager.FetchableResources.Reading;
using AzurLaneModManager.Ships.Skins;

namespace AzurLaneModManager.Ships.Fetching;

/// <summary>
/// One version of the game's ships and their skins, as the ship data file holds it (read by <see cref="ShipDataReader"/>) and the Api serves it.
/// </summary>
public class ShipData : IFetchableResourceData
{
    /// <summary>
    /// Which version of the data this is: a new one whenever the ships or their skins change.
    /// </summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Whether the data held values this build does not know, which <see cref="ShipDataReader"/> read as <see cref="ShipSkinKind.Unknown"/> or left out.
    /// A newer build reads the same version more fully, so a copy with unknown values is replaced by the next one even of the same version.
    /// </summary>
    public bool HasUnknownValues { get; set; }

    public List<Ship> Ships { get; set; } = [];
}
