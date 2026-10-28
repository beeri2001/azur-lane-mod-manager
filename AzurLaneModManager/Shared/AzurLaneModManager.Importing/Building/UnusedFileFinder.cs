using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Gives each proposed mod that has a directory of its own the files in it that it does not install, as its unused files
/// (<see cref="ProposedMod.UnusedFilePaths"/>): every file under that directory except the bundles and previews of the
/// proposed mods, the metadata file, and what is under another mod's own directory. A directory is a mod's own in the
/// layouts where a mod is a whole directory, and only when no other mod was found in it, except the mods split off it by
/// type: the mod that keeps the directory's name keeps the files (user, 2026-10-28). What lies outside every mod's own
/// directory (at the top of a mod pack, in a dump) belongs to no single mod and stays only left out.
/// </summary>
internal sealed class UnusedFileFinder
{
    private static readonly IReadOnlySet<ModLayout> OwnDirectoryLayouts = new HashSet<ModLayout> { ModLayout.ModDirectory, ModLayout.Variant, ModLayout.MetadataFile };

    /// <summary>
    /// Finds the unused files of the mods in <paramref name="plan"/>, whose files are placed, in the scanned
    /// <paramref name="root"/>.
    /// </summary>
    internal void Find(ScannedDirectory root, ImportPlanBuilder plan)
    {
        HashSet<string> modFilePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ProposedMod mod in plan.Mods)
        {
            foreach (ProposedFile file in mod.Files)
                modFilePaths.Add(file.SourcePath);

            if (mod.PreviewImagePath is not null)
                modFilePaths.Add(mod.PreviewImagePath);
        }

        IEnumerable<string> modDirectoryQuery =
            from mod in plan.Mods
            select mod.SourcePath;

        HashSet<string> modDirectories = modDirectoryQuery.ToHashSet(StringComparer.OrdinalIgnoreCase);

        // In the order the mods were found: a mod split off another by type comes after it.
        IEnumerable<IGrouping<string, ProposedMod>> directoryQuery =
            from mod in plan.Mods
            group mod by mod.SourcePath into directoryMods
            select directoryMods;

        List<IGrouping<string, ProposedMod>> directories = directoryQuery.ToList();

        foreach (IGrouping<string, ProposedMod> directoryMods in directories)
        {
            if (!IsOwnDirectory(directoryMods.ToList()))
                continue;

            ProposedMod owner = directoryMods.First();
            ScannedDirectory? directory = FindDirectory(root, owner.SourcePath);
            if (directory is not null)
                owner.KeepUnusedFiles(CollectUnusedFilePaths(directory, modFilePaths, modDirectories));
        }
    }

    // One mod found in a whole directory, or one with the mods split off it by type (each of which says so).
    private static bool IsOwnDirectory(IReadOnlyList<ProposedMod> directoryMods)
    {
        if (!OwnDirectoryLayouts.Contains(directoryMods[0].Layout))
            return false;

        return directoryMods.Count == 1 || directoryMods.All(mod => mod.ManualReviewReasons.Contains(ManualReviewReason.SplitByType));
    }

    private static ScannedDirectory? FindDirectory(ScannedDirectory directory, string path)
    {
        if (string.Equals(directory.Path, path, StringComparison.OrdinalIgnoreCase))
            return directory;

        foreach (ScannedDirectory subdirectory in directory.Directories)
        {
            if (path.StartsWith(subdirectory.Path + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || string.Equals(subdirectory.Path, path, StringComparison.OrdinalIgnoreCase))
                return FindDirectory(subdirectory, path);
        }

        return null;
    }

    // Paths the mod server would refuse (see ModDirectoryLayout.NormalizeUnusedFilePath), or that only differ in letter
    // case from one kept already, are left out with the rest.
    private static List<string> CollectUnusedFilePaths(ScannedDirectory modDirectory, HashSet<string> modFilePaths, HashSet<string> modDirectories)
    {
        List<string> unusedFilePaths = [];
        HashSet<string> keptPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (ScannedFile file in EnumerateFiles(modDirectory, modDirectories))
        {
            if (modFilePaths.Contains(file.Path))
                continue;

            bool isMetadataFile = string.Equals(Path.GetDirectoryName(file.Path), modDirectory.Path, StringComparison.OrdinalIgnoreCase)
                && string.Equals(file.Name, ModMetadataFile.FileName, StringComparison.OrdinalIgnoreCase);
            if (isMetadataFile)
                continue;

            string relativePath = Path.GetRelativePath(modDirectory.Path, file.Path).Replace(Path.DirectorySeparatorChar, '/');
            if (!IsValidUnusedFilePath(relativePath) || !keptPaths.Add(relativePath))
                continue;

            unusedFilePaths.Add(relativePath);
        }

        unusedFilePaths.Sort(StringComparer.Ordinal);
        return unusedFilePaths;
    }

    // Every file under the directory, but not under a subdirectory that is another mod's own.
    private static IEnumerable<ScannedFile> EnumerateFiles(ScannedDirectory directory, HashSet<string> modDirectories)
    {
        foreach (ScannedFile file in directory.Files)
            yield return file;

        foreach (ScannedDirectory subdirectory in directory.Directories)
        {
            if (modDirectories.Contains(subdirectory.Path))
                continue;

            foreach (ScannedFile file in EnumerateFiles(subdirectory, modDirectories))
                yield return file;
        }
    }

    private static bool IsValidUnusedFilePath(string path)
    {
        try
        {
            ModDirectoryLayout.NormalizeUnusedFilePath(path);
            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
