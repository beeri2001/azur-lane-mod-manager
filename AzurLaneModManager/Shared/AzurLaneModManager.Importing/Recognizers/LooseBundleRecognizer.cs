using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A bundle that is in no game directory (layout E) is a mod of its own, named after the file. Nothing tells its game
/// directory (and so its category), so the user picks it when reviewing the plan, until there is a way to recognize
/// loose bundles correctly (user, 2026-10-04).
/// </summary>
internal sealed class LooseBundleRecognizer : IDirectoryRecognizer
{
    public void Recognize(DirectoryClaim directory, ImportPlanBuilder plan)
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
    internal void ProposeLooseBundle(ScannedFile file, string directoryPath, ImportPlanBuilder plan)
    {
        ProposedMod mod = ProposedMod.Factory.Create(file.Name, null, [new ProposedFile(file.Path, file.Name, null)], null, directoryPath, ModLayout.LooseBundle);
        mod.AddManualReviewReason(ManualReviewReason.GameDirectoryUnknown);
        plan.AddMod(mod);
    }
}
