using System.Windows.Input;

namespace AzurLaneModManager.DesktopApp.ViewModels.Ships;

/// <summary>
/// One ship in the <see cref="ShipPicker"/>: one of the mod's ships, which tapping removes, or one found for what is
/// typed, which tapping chooses.
/// </summary>
public sealed class ShipChip
{
    public int ShipId { get; }

    public string Name { get; }

    /// <summary>
    /// What tapping the ship does; its parameter is this chip.
    /// </summary>
    public ICommand Command { get; }

    public ShipChip(int shipId, string name, ICommand command)
    {
        ShipId = shipId;
        Name = name;
        Command = command;
    }
}
