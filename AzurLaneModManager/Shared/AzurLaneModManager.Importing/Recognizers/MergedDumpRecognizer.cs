using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory whose bundles belong to more than one mod (<see cref="BundleGrouper"/>) holds several skins (layout D): it is split into a mod per group, each
///  named after its group and marked for a manual review.
/// A bundle's group comes from the name it gives itself, not from the file's name.
/// A split mod's preview is the image in the directory named after it (<see cref="SplitModPreviewMatcher"/>); the other images show the whole dump or nothing of it.
/// Their tags come from their own bundles, like every mod's.
/// </summary>
internal sealed class MergedDumpRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;
    private readonly BundleGrouper _bundleGrouper;
    private readonly SplitModPreviewMatcher _splitModPreviewMatcher;

    internal MergedDumpRecognizer(ModDirectoryReader modDirectoryReader, BundleGrouper bundleGrouper, SplitModPreviewMatcher splitModPreviewMatcher)
    {
        _modDirectoryReader = modDirectoryReader;
        _bundleGrouper = bundleGrouper;
        _splitModPreviewMatcher = splitModPreviewMatcher;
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

        // Stray files of another skin do not split it either: it stays one mod (ModDirectoryRecognizer), which cannot be uploaded until they are gone from its directory.
        IReadOnlyList<ProposedFile> otherSkinFiles = _bundleGrouper.FindFilesOfOtherSkins(skins);
        if (otherSkinFiles.Count > 0)
        {
            foreach (ProposedFile file in otherSkinFiles)
                file.MarkAsOfOtherSkin();

            return;
        }

        Dictionary<string, string> namesByKey = skins.ToDictionary(skin => skin.Key, skin => _bundleGrouper.GetModName(skin, ships));
        IReadOnlyDictionary<string, ScannedFile> previewsByKey = _splitModPreviewMatcher.Match(shape.Directory, namesByKey, ships);

        foreach (IGrouping<string, ProposedFile> skin in skins)
            plan.AddMod(ProposedMod.Factory.CreateSplitMod(namesByKey[skin.Key], skin, previewsByKey.GetValueOrDefault(skin.Key)?.Path, shape.Directory.Path, ModLayout.MergedDump, shape.Directory.Path));

        _modDirectoryReader.ReportUnusedImages(shape.Directory, [.. previewsByKey.Values], plan);
        _modDirectoryReader.ReportLeftovers(shape, plan);
        directory.ClaimAllButBundles();
    }
}
