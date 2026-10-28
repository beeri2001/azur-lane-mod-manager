using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// Game directories loose in a mod-pack (layout C), also with extra words in their names ("spinepainting -New5"): their
/// bundles are taken together, across all of them, and split into a mod per group (<see cref="BundleGrouper"/>). So a
/// mod-pack sorted per game directory gives one mod per skin, with its bundles from every game directory. Their
/// subdirectories follow the rules of a mod directory: one without bundles gets an issue of its own, one with bundles
/// makes its loose game directory invalid.
/// </summary>
internal sealed class LooseGameDirectoryRecognizer : IDirectoryRecognizer
{
    private readonly BundleGrouper _bundleGrouper;

    internal LooseGameDirectoryRecognizer(BundleGrouper bundleGrouper)
    {
        _bundleGrouper = bundleGrouper;
    }

    public void Recognize(DirectoryClaim directory, ShipIndex ships, ImportPlanBuilder plan)
    {
        IEnumerable<(ScannedDirectory GameDirectory, string GameDirectoryName)> gameDirectoryQuery =
            from subdirectory in directory.UnclaimedDirectories
            where subdirectory.HasAnyBundleRecursive
            let gameDirectoryName = KnownGameDirectories.FindGameDirectoryPrefix(subdirectory.Name)
            where gameDirectoryName is not null
            select (subdirectory, gameDirectoryName!);

        List<(ScannedDirectory GameDirectory, string GameDirectoryName)> gameDirectories = gameDirectoryQuery.ToList();
        List<(ScannedDirectory GameDirectory, string GameDirectoryName)> validGameDirectories = [];

        foreach ((ScannedDirectory gameDirectory, string gameDirectoryName) in gameDirectories)
        {
            directory.Claim(gameDirectory);

            ScannedDirectory? directoryWithBundles = gameDirectory.Directories.FirstOrDefault(subdirectory => subdirectory.HasAnyBundleRecursive);
            if (directoryWithBundles is not null)
                plan.AddIssue(gameDirectory.Path, ImportIssueReason.DirectoryInGameDirectory, $"{gameDirectory.Name}/{directoryWithBundles.Name}");
            else
                validGameDirectories.Add((gameDirectory, gameDirectoryName));
        }

        IEnumerable<ProposedFile> bundleQuery =
            from gameDirectory in validGameDirectories
            from file in gameDirectory.GameDirectory.Files
            where file.Kind == FileKind.Bundle
            select ProposedFile.Factory.FromScannedFile(file, gameDirectory.GameDirectoryName);

        IEnumerable<ScannedFile> otherFileQuery =
            from gameDirectory in validGameDirectories
            from file in gameDirectory.GameDirectory.Files
            where file.Kind != FileKind.Bundle
            select file;

        IEnumerable<ScannedDirectory> directoryWithoutBundlesQuery =
            from gameDirectory in validGameDirectories
            from subdirectory in gameDirectory.GameDirectory.Directories
            select subdirectory;

        List<IGrouping<string, ProposedFile>> skins = _bundleGrouper.Group(bundleQuery, ships);
        List<ScannedFile> otherFiles = otherFileQuery.ToList();
        List<ScannedDirectory> directoriesWithoutBundles = directoryWithoutBundlesQuery.ToList();

        foreach (IGrouping<string, ProposedFile> skin in skins)
            plan.AddMod(ProposedMod.Factory.CreateSplitMod(skin.Key, skin, directory.Directory.Path, ModLayout.LooseGameDirectory));

        foreach (ScannedFile otherFile in otherFiles)
            plan.AddFileIssue(otherFile, isInGameDirectory: true);

        foreach (ScannedDirectory directoryWithoutBundles in directoriesWithoutBundles)
            plan.AddIssue(directoryWithoutBundles.Path, directoryWithoutBundles.HasAnyFileRecursive ? ImportIssueReason.NoBundles : ImportIssueReason.EmptyDirectory);
    }
}
