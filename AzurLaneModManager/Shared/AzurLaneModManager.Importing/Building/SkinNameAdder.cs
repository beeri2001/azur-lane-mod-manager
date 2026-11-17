using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Recognizers;
using AzurLaneModManager.Mods;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Gives a skin named after its ship alone, whose name another proposed mod has too (letter case ignored), its skin's name after the ship's, as a mod split from a
///  dump is named (<see cref="BundleGrouper.GetModName"/>), and marks it for the user's check (user, 2026-11-07).
/// Two mods of the same skin still share their name after it: the user tells them apart in the review.
/// A mod in the suite's own format keeps the name its metadata file gives it.
/// </summary>
internal sealed class SkinNameAdder
{
    private readonly BundleGrouper _bundleGrouper;
    private readonly ShipAndCharacterService _shipAndCharacterService;

    internal SkinNameAdder(BundleGrouper bundleGrouper, ShipAndCharacterService shipAndCharacterService)
    {
        _bundleGrouper = bundleGrouper;
        _shipAndCharacterService = shipAndCharacterService;
    }

    /// <summary>
    /// Adds the skin's name to those mods of <paramref name="plan"/>, whose ships are found, as the app's ships name it.
    /// </summary>
    internal void AddSkinNames(ImportPlanBuilder plan)
    {
        IEnumerable<ProposedMod> clashingModQuery =
            from sameName in plan.Mods.GroupBy(mod => mod.ModDraft.Name, StringComparer.OrdinalIgnoreCase)
            where sameName.Count() > 1
            from mod in sameName
            select mod;

        List<ProposedMod> clashingMods = clashingModQuery.ToList();

        foreach (ProposedMod mod in clashingMods)
        {
            string? skinModName = FindSkinModName(mod);
            if (skinModName is null)
                continue;

            mod.ModDraft.Name = skinModName;
            mod.AddManualReviewReason(ManualReviewReason.SkinNameAdded);
        }
    }

    // The name of a skin of one ship that is named after that ship, from its ship and skin; null for any other mod.
    private string? FindSkinModName(ProposedMod mod)
    {
        if (mod.Layout == ModLayout.MetadataFile || mod.ModDraft.Category != ModConstants.Categories.Skin || mod.ModDraft.ShipOrCharacterIds.Count != 1)
            return null;

        string? shipName = _shipAndCharacterService.Index.Ships.FindName(mod.ModDraft.ShipOrCharacterIds[0]);
        if (!string.Equals(mod.ModDraft.Name, shipName, StringComparison.OrdinalIgnoreCase))
            return null;

        List<IGrouping<string, ProposedFile>> skins = _bundleGrouper.Group(mod.Files);

        return skins.Count == 1 ? _bundleGrouper.GetModName(skins[0]) : null;
    }
}
