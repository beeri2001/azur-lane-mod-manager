using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A directory with no bundle anywhere under it holds no mod: one issue for the whole directory, so its files do not each get one.
/// The planner does not use it on the directory it was pointed at, so that one never gets this issue itself: its subdirectories get theirs, and an empty one simply
///  gives an empty plan.
/// </summary>
internal sealed class DirectoryWithoutBundlesRecognizer : IDirectoryRecognizer
{
    public void Recognize(DirectoryClaim directory, ShipAndCharacterIndex index, ImportPlanBuilder plan)
    {
        ScannedDirectory scannedDirectory = directory.Directory;
        if (scannedDirectory.HasAnyBundleRecursive)
            return;

        plan.AddIssue(scannedDirectory.Path, scannedDirectory.HasAnyFileRecursive ? ImportIssueReason.NoBundles : ImportIssueReason.EmptyDirectory);
        directory.ClaimAll();
    }
}
