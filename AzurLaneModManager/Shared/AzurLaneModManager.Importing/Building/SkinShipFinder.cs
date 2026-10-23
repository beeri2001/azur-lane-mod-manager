using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Gives each proposed skin its ship, from its bundles' names: a bundle's base name (<see cref="BundleNameRules.GetBaseName"/>)
/// is the painting key of one of the game's skins, and so names that skin's ship. A skin gets a ship only when every one of
/// its bundles that names a known skin names the same ship; any other mod gets none, and a mod in the suite's own format
/// keeps the ships of its metadata file.
/// </summary>
internal sealed class SkinShipFinder
{
    internal void FindShips(ImportPlanBuilder plan, ShipIndex ships)
    {
        foreach (ProposedMod mod in plan.Mods)
        {
            if (mod.Layout == ModLayout.MetadataFile)
                continue;

            mod.ModDraft.ShipIds = mod.ModDraft.Category == ModConstants.Categories.Skin ? FindShipIds(mod, ships) : [];
        }
    }

    private static List<int> FindShipIds(ProposedMod mod, ShipIndex ships)
    {
        IEnumerable<int> query =
            from skin in mod.Files.Select(file => ships.FindSkin(BundleNameRules.GetBaseName(file.FileName))).OfType<ShipSkin>()
            select skin.ShipId;

        List<int> shipIds = query.Distinct().ToList();

        return shipIds.Count == 1 ? shipIds : [];
    }
}
