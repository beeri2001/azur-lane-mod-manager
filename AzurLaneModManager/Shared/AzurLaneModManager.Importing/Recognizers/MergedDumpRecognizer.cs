using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Rules;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory whose bundles have more than one base name holds several skins (layout D): it is split into a mod per
/// base name, each named after its base name and marked for a manual review. A bundle's base name comes from the name it
/// gives itself, not from the file's name. The split mods get no preview from the directory, since that shows the whole
/// dump; their tags come from their own bundles, like every mod's.
/// </summary>
internal sealed class MergedDumpRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;
    private readonly BundleNameParser _bundleNameParser;

    internal MergedDumpRecognizer(ModDirectoryReader modDirectoryReader, BundleNameParser bundleNameParser)
    {
        _modDirectoryReader = modDirectoryReader;
        _bundleNameParser = bundleNameParser;
    }

    public void Recognize(DirectoryClaim directory, ImportPlanBuilder plan)
    {
        ModDirectoryShape? shape = directory.ModDirectoryShape;
        if (shape is null || shape.Variants.Count > 0 || !directory.IsUntouched)
            return;

        IEnumerable<IGrouping<string, ProposedFile>> skinQuery =
            from file in shape.Bundles
            group file by _bundleNameParser.GetBaseName(file.FileName) into skin
            select skin;

        // A file that is not a usable bundle makes no skin of its own: a stray copy in a mod directory does not split it.
        List<IGrouping<string, ProposedFile>> skins = skinQuery.ToList();
        if (skins.Count(skin => skin.Any(file => file.GameDirectory is not null)) < 2)
            return;

        foreach (IGrouping<string, ProposedFile> skin in skins)
            plan.AddMod(ProposedMod.Factory.CreateSplitMod(skin.Key, skin, shape.Directory.Path, ModLayout.MergedDump));

        _modDirectoryReader.ReportUnusedImages(shape.Directory, preview: null, plan);
        _modDirectoryReader.ReportLeftovers(shape, plan);
        directory.ClaimAllButBundles();
    }
}
