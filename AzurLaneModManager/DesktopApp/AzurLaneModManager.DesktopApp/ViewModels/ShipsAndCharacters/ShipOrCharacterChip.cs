using System.Windows.Input;

namespace AzurLaneModManager.DesktopApp.ViewModels.ShipsAndCharacters;

/// <summary>
/// One ship or character in the <see cref="ShipOrCharacterPicker"/>: one of the mod's, which tapping removes, or one found for what is typed, which tapping chooses.
/// </summary>
public sealed class ShipOrCharacterChip
{
    public int Id { get; }

    public string Name { get; }

    /// <summary>
    /// What tapping the chip does; its parameter is this chip.
    /// </summary>
    public ICommand Command { get; }

    public ShipOrCharacterChip(int id, string name, ICommand command)
    {
        Id = id;
        Name = name;
        Command = command;
    }
}
