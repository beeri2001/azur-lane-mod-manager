using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The names both apps show for a mod's ships or characters: each one's English name, or its Japanese name when it has no English one, or "#30311" while its
///  name is not known (<see cref="ShipAndCharacterIndex.FindName"/>).
/// </summary>
public sealed class ShipOrCharacterNameFormatter
{
    /// <summary>
    /// The names of the ships or characters <paramref name="shipOrCharacterIds"/>, in their order, as <paramref name="index"/> has them: "Takao, Atago"; empty for
    ///  none.
    /// </summary>
    public string FormatNames(IEnumerable<int> shipOrCharacterIds, ShipAndCharacterIndex index) =>
        DisplayableText.Mod.ShipOrCharacterNames(shipOrCharacterIds.Select(shipOrCharacterId => FormatName(shipOrCharacterId, index)));

    /// <summary>
    /// The name of the ship or character <paramref name="shipOrCharacterId"/> as <paramref name="index"/> has it.
    /// </summary>
    public string FormatName(int shipOrCharacterId, ShipAndCharacterIndex index) =>
        index.FindName(shipOrCharacterId) ?? DisplayableText.Mod.UnknownShipOrCharacter(shipOrCharacterId);
}
