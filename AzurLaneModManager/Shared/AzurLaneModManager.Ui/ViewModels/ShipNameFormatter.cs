using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The names both apps show for a mod's ships: each ship's English name, or its Japanese name when it has no English one,
/// or "Ship 30311" while its name is not known.
/// </summary>
public sealed class ShipNameFormatter
{
    /// <summary>
    /// The names of the ships <paramref name="shipIds"/>, in their order, as <paramref name="ships"/> has them: "Takao,
    /// Atago"; empty for no ship.
    /// </summary>
    public string FormatNames(IEnumerable<int> shipIds, ShipIndex ships) =>
        DisplayableText.Mod.ShipNames(shipIds.Select(shipId => ships.FindName(shipId) ?? DisplayableText.Mod.UnknownShip(shipId)));
}
