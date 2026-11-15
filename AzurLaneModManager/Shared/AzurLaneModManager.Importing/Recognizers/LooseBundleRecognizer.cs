using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// Bundles that are in no game directory (layout E), side by side in one directory, are grouped as a dump's are (<see cref="BundleGrouper"/>): the bundles of one skin
///  are one mod, split off the directory like a dump's skin and named the same way (user, 2026-11-07).
/// A bundle alone in its group is a mod of its own, named after the file.
/// Its game directory (and so its category) comes from the game path its bundle names; its name alone never decides it (user, 2026-10-04).
/// A file that is not a usable bundle is left out (<see cref="InvalidGameFileFilter"/>), and with it the mod it would have been.
/// </summary>
internal sealed class LooseBundleRecognizer : IDirectoryRecognizer
{
    private readonly BundleGrouper _bundleGrouper;

    internal LooseBundleRecognizer(BundleGrouper bundleGrouper)
    {
        _bundleGrouper = bundleGrouper;
    }

    public void Recognize(DirectoryClaim directory, ShipAndCharacterIndex index, ImportPlanBuilder plan)
    {
        IEnumerable<ScannedFile> query =
            from file in directory.UnclaimedFiles
            where file.Kind == FileKind.Bundle
            select file;

        List<ScannedFile> looseBundles = query.ToList();

        IEnumerable<ProposedFile> bundleQuery =
            from looseBundle in looseBundles
            select ProposedFile.Factory.FromScannedFile(looseBundle, null);

        List<IGrouping<string, ProposedFile>> groups = _bundleGrouper.Group(bundleQuery, index);

        string directoryPath = directory.Directory.Path;
        foreach (IGrouping<string, ProposedFile> group in groups)
        {
            List<ProposedFile> files = group.ToList();
            if (files.Count == 1)
                plan.AddMod(ProposedMod.Factory.Create(Path.GetFileName(files[0].SourcePath), files, null, directoryPath, ModLayout.LooseBundle));
            else
                plan.AddMod(ProposedMod.Factory.CreateSplitMod(_bundleGrouper.GetModName(group, index), files, previewImagePath: null, directoryPath, ModLayout.LooseBundle));
        }

        foreach (ScannedFile looseBundle in looseBundles)
            directory.Claim(looseBundle);
    }

    /// <summary>
    /// Proposes <paramref name="file"/> as a mod of its own, found in the directory at <paramref name="directoryPath"/>.
    /// </summary>
    internal void ProposeLooseBundle(ScannedFile file, string directoryPath, ImportPlanBuilder plan) =>
        plan.AddMod(ProposedMod.Factory.Create(file.Name, [ProposedFile.Factory.FromScannedFile(file, null)], null, directoryPath, ModLayout.LooseBundle));
}
