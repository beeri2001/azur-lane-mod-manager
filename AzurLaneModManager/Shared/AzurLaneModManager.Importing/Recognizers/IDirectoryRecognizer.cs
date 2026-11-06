using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// Recognizes one layout in a directory.
/// It claims what it recognizes (the whole directory, or some of its subdirectories and files) and adds the mods and issues for it to the plan, or leaves the directory alone.
/// The game's ships tell the skins in a dump apart.
/// </summary>
internal interface IDirectoryRecognizer
{
    void Recognize(DirectoryClaim directory, ShipIndex ships, ImportPlanBuilder plan);
}
