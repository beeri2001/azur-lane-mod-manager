using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory whose bundles belong to more than one mod (<see cref="BundleGrouper"/>) holds several skins (layout
/// D): it is split into a mod per group, each named after its group and marked for a manual review. A bundle's group
/// comes from the name it gives itself, not from the file's name. The split mods get no preview from the directory, since
/// that shows the whole dump; their tags come from their own bundles, like every mod's.
/// </summary>
internal sealed class MergedDumpRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;
    private readonly BundleGrouper _bundleGrouper;

    internal MergedDumpRecognizer(ModDirectoryReader modDirectoryReader, BundleGrouper bundleGrouper)
    {
        _modDirectoryReader = modDirectoryReader;
        _bundleGrouper = bundleGrouper;
    }

    public void Recognize(DirectoryClaim directory, ShipIndex ships, ImportPlanBuilder plan)
    {
        ModDirectoryShape? shape = directory.ModDirectoryShape;
        if (shape is null || shape.Variants.Count > 0 || !directory.IsUntouched)
            return;

        // A file that is not a usable bundle makes no skin of its own: a stray copy in a mod directory does not split it.
        List<IGrouping<string, ProposedFile>> skins = _bundleGrouper.Group(shape.Bundles, ships);
        if (skins.Count(skin => skin.Any(file => file.GameDirectory is not null)) < 2)
            return;

        // Stray files of another skin do not split it either: it stays one mod (ModDirectoryRecognizer), which cannot be
        // uploaded until they are gone from its directory.
        IReadOnlyList<ProposedFile> otherSkinFiles = _bundleGrouper.FindFilesOfOtherSkins(skins);
        if (otherSkinFiles.Count > 0)
        {
            foreach (ProposedFile file in otherSkinFiles)
                file.MarkAsOfOtherSkin();

            return;
        }

        foreach (IGrouping<string, ProposedFile> skin in skins)
            plan.AddMod(ProposedMod.Factory.CreateSplitMod(_bundleGrouper.GetModName(skin, ships), skin, shape.Directory.Path, ModLayout.MergedDump, shape.Directory.Path));

        _modDirectoryReader.ReportUnusedImages(shape.Directory, preview: null, plan);
        _modDirectoryReader.ReportLeftovers(shape, plan);
        directory.ClaimAllButBundles();
    }
}
