using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A bundle that is in no game directory (layout E) is a mod of its own, named after the file. Its game directory (and so
/// its category) comes from the game path its bundle names; its name alone never decides it (user, 2026-10-04). A file
/// that is not a usable bundle is left out (<see cref="InvalidGameFileFilter"/>), and with it the mod it would have been.
/// </summary>
internal sealed class LooseBundleRecognizer : IDirectoryRecognizer
{
    public void Recognize(DirectoryClaim directory, ShipIndex ships, ImportPlanBuilder plan)
    {
        IEnumerable<ScannedFile> query =
            from file in directory.UnclaimedFiles
            where file.Kind == FileKind.Bundle
            select file;

        List<ScannedFile> looseBundles = query.ToList();

        foreach (ScannedFile looseBundle in looseBundles)
        {
            ProposeLooseBundle(looseBundle, directory.Directory.Path, plan);
            directory.Claim(looseBundle);
        }
    }

    /// <summary>
    /// Proposes <paramref name="file"/> as a mod of its own, found in the directory at <paramref name="directoryPath"/>.
    /// </summary>
    internal void ProposeLooseBundle(ScannedFile file, string directoryPath, ImportPlanBuilder plan) =>
        plan.AddMod(ProposedMod.Factory.Create(file.Name, [ProposedFile.Factory.FromScannedFile(file, null)], null, directoryPath, ModLayout.LooseBundle));
}
