using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A directory that holds one mod directory with the bundles of one skin and otherwise only images, at least one, such as an inner "mod" directory next to the mod's
///  pictures: the outer directory is the mod, named after it without its trailing tags, with the largest image of either directory as its preview (user, 2026-11-07).
/// Next to it may be directories of only files without bundles, such as the sprites extracted from its bundles, each reported as in a mod directory (user, 2026-11-07).
/// A directory holding only a mod directory, such as a downloads directory with one mod in it, names no mod; nor does one with other files or other directories with
///  directories, or around a mod directory with several skins or with bundles directly in it, which are found as they are without it.
/// </summary>
internal sealed class WrappedModDirectoryRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;
    private readonly BundleGrouper _bundleGrouper;

    internal WrappedModDirectoryRecognizer(ModDirectoryReader modDirectoryReader, BundleGrouper bundleGrouper)
    {
        _modDirectoryReader = modDirectoryReader;
        _bundleGrouper = bundleGrouper;
    }

    public void Recognize(DirectoryClaim directory, ShipIndex ships, ImportPlanBuilder plan)
    {
        ScannedDirectory outerDirectory = directory.Directory;
        if (directory.ModDirectoryShape is not null || !directory.IsUntouched)
            return;

        if (outerDirectory.Files.Count == 0 || outerDirectory.Files.Any(file => file.Kind != FileKind.Image))
            return;

        IEnumerable<ScannedDirectory> bundleDirectoryQuery =
            from subdirectory in outerDirectory.Directories
            where subdirectory.HasAnyBundleRecursive
            select subdirectory;

        List<ScannedDirectory> bundleDirectories = bundleDirectoryQuery.ToList();
        if (bundleDirectories.Count != 1)
            return;

        ScannedDirectory modDirectory = bundleDirectories[0];

        IEnumerable<ScannedDirectory> otherDirectoryQuery =
            from subdirectory in outerDirectory.Directories
            where subdirectory != modDirectory
            select subdirectory;

        List<ScannedDirectory> otherDirectories = otherDirectoryQuery.ToList();
        if (otherDirectories.Any(otherDirectory => otherDirectory.Directories.Count > 0))
            return;

        ModDirectoryShape? shape = ModDirectoryShape.Factory.TryRead(modDirectory);
        if (shape is null || shape.Variants.Count > 0 || shape.Bundles.Count == 0)
            return;

        if (shape.Directory.Files.Any(file => file.Kind == FileKind.Bundle))
            return;

        List<IGrouping<string, ProposedFile>> skins = _bundleGrouper.Group(shape.Bundles, ships);
        if (skins.Count(skin => skin.Any(file => file.GameDirectory is not null)) > 1)
            return;

        string name = ModNameRules.RemoveTags(outerDirectory.Name);
        ScannedFile? preview = _modDirectoryReader.ChoosePreview(outerDirectory.Files.Concat(shape.Directory.Files));

        plan.AddMod(ProposedMod.Factory.Create(name, shape.Bundles, preview?.Path, outerDirectory.Path, ModLayout.ModDirectory, outerDirectory.Path));

        _modDirectoryReader.ReportUnusedImages(outerDirectory, preview, plan);
        _modDirectoryReader.ReportUnusedImages(shape.Directory, preview, plan);
        _modDirectoryReader.ReportLeftovers(shape, plan);
        foreach (ScannedDirectory otherDirectory in otherDirectories)
            plan.AddIssue(otherDirectory.Path, otherDirectory.HasAnyFileRecursive ? ImportIssueReason.NoBundles : ImportIssueReason.EmptyDirectory);

        directory.ClaimAll();
    }
}
