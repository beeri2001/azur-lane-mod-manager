using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Rules;

namespace AzurLaneModManager.Importing.Models.Recognizers;

/// <summary>
/// A directory read as a mod directory: its game directories, its variants, and the other directories in it. A directory
/// is a mod directory when it has a game directory or a variant, and every other directory in it holds only files (a
/// directory with directories of its own makes it a mod-pack instead).
/// </summary>
internal sealed class ModDirectoryShape
{
    internal ScannedDirectory Directory { get; }

    /// <summary>
    /// The subdirectories named like a game directory (letter case ignored).
    /// </summary>
    internal IReadOnlyList<ScannedDirectory> GameDirectories { get; }

    /// <summary>
    /// The subdirectories with a variant name that are mod directories themselves; a variant has no variants of its own.
    /// </summary>
    internal IReadOnlyList<ModDirectoryShape> Variants { get; }

    /// <summary>
    /// The other subdirectories that hold bundles, each holding only files: a misspelled game directory, or other versions
    /// of the mod's files. Their bundles go where they name, like those in the game directories (user, 2026-10-29).
    /// </summary>
    internal IReadOnlyList<ScannedDirectory> OtherBundleDirectories { get; }

    /// <summary>
    /// The other subdirectories, each holding only files and no bundle: something that is not part of the mod.
    /// </summary>
    internal IReadOnlyList<ScannedDirectory> OtherDirectories { get; }

    /// <summary>
    /// The bundles directly in the game directories and the <see cref="OtherBundleDirectories"/>, each where it names, in
    /// their fixed order; also the files without an extension that are not usable bundles, which the planner leaves out of
    /// the mod (<see cref="InvalidGameFileFilter"/>).
    /// </summary>
    internal IReadOnlyList<ProposedFile> Bundles { get; }

    /// <summary>
    /// The files directly in the game directories and the <see cref="OtherBundleDirectories"/> that are not bundles
    /// (images, notes, ...).
    /// </summary>
    internal IReadOnlyList<ScannedFile> OtherFiles { get; }

    private ModDirectoryShape(ScannedDirectory directory, IReadOnlyList<ScannedDirectory> gameDirectories, IReadOnlyList<ModDirectoryShape> variants, IReadOnlyList<ScannedDirectory> otherDirectories)
    {
        Directory = directory;
        GameDirectories = gameDirectories;
        Variants = variants;

        IEnumerable<ScannedDirectory> otherBundleDirectoryQuery =
            from otherDirectory in otherDirectories
            where otherDirectory.HasAnyBundleRecursive
            select otherDirectory;

        IEnumerable<ScannedDirectory> otherDirectoryQuery =
            from otherDirectory in otherDirectories
            where !otherDirectory.HasAnyBundleRecursive
            select otherDirectory;

        OtherBundleDirectories = otherBundleDirectoryQuery.ToList();
        OtherDirectories = otherDirectoryQuery.ToList();

        // A directory that is no game directory stands for the one its name says, so its bundles are named otherwise.
        IEnumerable<(ScannedDirectory Directory, string? GameDirectory)> gameDirectoryQuery =
            from gameDirectory in gameDirectories
            select (gameDirectory, KnownGameDirectories.FindExactMatch(gameDirectory.Name));

        IEnumerable<(ScannedDirectory Directory, string? GameDirectory)> namedDirectoryQuery =
            from otherDirectory in OtherBundleDirectories
            select (otherDirectory, (string?)otherDirectory.Name.ToLowerInvariant());

        List<(ScannedDirectory Directory, string? GameDirectory)> bundleDirectories = [.. gameDirectoryQuery, .. namedDirectoryQuery];

        IEnumerable<ProposedFile> bundleQuery =
            from bundleDirectory in bundleDirectories
            from file in bundleDirectory.Directory.Files
            where file.Kind == FileKind.Bundle
            select ProposedFile.Factory.FromScannedFile(file, bundleDirectory.GameDirectory);

        IEnumerable<ScannedFile> otherFileQuery =
            from bundleDirectory in bundleDirectories
            from file in bundleDirectory.Directory.Files
            where file.Kind != FileKind.Bundle
            select file;

        Bundles = ImportPlanBuilder.SortFiles(bundleQuery);
        OtherFiles = otherFileQuery.ToList();
    }

    /// <summary>
    /// What makes the mod directory invalid, in the directory itself or in one of its variants: a directory with bundles
    /// inside a game directory. Empty when the mod directory is valid.
    /// </summary>
    internal List<ModDirectoryProblem> FindProblems() =>
        FindProblems(string.Empty);

    // The prefix is the path of a variant within the mod directory, so the detail says where the problem is.
    private List<ModDirectoryProblem> FindProblems(string prefix)
    {
        IEnumerable<ModDirectoryProblem> directoryInGameDirectoryQuery =
            from gameDirectory in GameDirectories
            from subdirectory in gameDirectory.Directories
            where subdirectory.HasAnyBundleRecursive
            select new ModDirectoryProblem(ImportIssueReason.DirectoryInGameDirectory, $"{prefix}{gameDirectory.Name}/{subdirectory.Name}");

        IEnumerable<ModDirectoryProblem> variantProblemQuery =
            from variant in Variants
            from problem in variant.FindProblems($"{prefix}{variant.Directory.Name}/")
            select problem;

        return [.. directoryInGameDirectoryQuery, .. variantProblemQuery];
    }

    /// <summary>
    /// Reads a directory as a mod directory.
    /// </summary>
    internal static class Factory
    {
        /// <summary>
        /// The directory read as a mod directory, or null when it is not one.
        /// </summary>
        internal static ModDirectoryShape? TryRead(ScannedDirectory directory) =>
            TryRead(directory, canHaveVariants: true);

        private static ModDirectoryShape? TryRead(ScannedDirectory directory, bool canHaveVariants)
        {
            List<ScannedDirectory> gameDirectories = [];
            List<ModDirectoryShape> variants = [];
            List<ScannedDirectory> otherDirectories = [];

            foreach (ScannedDirectory subdirectory in directory.Directories)
            {
                if (KnownGameDirectories.FindExactMatch(subdirectory.Name) is not null)
                {
                    gameDirectories.Add(subdirectory);
                    continue;
                }

                ModDirectoryShape? variant = canHaveVariants && ModNameRules.IsVariantName(subdirectory.Name) ? TryRead(subdirectory, canHaveVariants: false) : null;
                if (variant is not null)
                    variants.Add(variant);
                else if (subdirectory.Directories.Count == 0)
                    otherDirectories.Add(subdirectory);
                else
                    return null;
            }

            if (gameDirectories.Count == 0 && variants.Count == 0)
                return null;

            return new ModDirectoryShape(directory, gameDirectories, variants, otherDirectories);
        }
    }
}
