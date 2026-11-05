using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.Importing.Reviewing;

/// <summary>
/// Finds what the review shows as not installed: the importer's issues that no proposed mod keeps, and of each mod its
/// unused files and the files left out of it, each with the importer's issue for it.
/// </summary>
public sealed class LeftOutFileFinder
{
    /// <summary>
    /// The issues of <paramref name="plan"/> that none of its mods keeps as an unused file: what the importer put in no
    /// mod.
    /// </summary>
    public IReadOnlyList<ImportIssue> FindLeftOutIssues(ImportPlan plan)
    {
        IEnumerable<ImportIssue> query =
            from issue in plan.Issues
            where !IsKeptByMod(issue, plan.Mods)
            select issue;

        return query.ToList();
    }

    /// <summary>
    /// What the import does not install of each of <paramref name="mods"/>, in their order, with the importer's
    /// <paramref name="issues"/> for them (none for mods reviewed again). A file one mod cannot use can be another's
    /// unused file: a mod split by type has its directory's files kept by the mod that keeps the name.
    /// </summary>
    public IReadOnlyList<ModLeftOutFiles> FindForMods(
        IReadOnlyList<ReviewedMod> mods,
        IReadOnlyList<ImportIssue> issues)
    {
        Dictionary<string, ImportIssue> issuesByPath =
            new Dictionary<string, ImportIssue>(StringComparer.OrdinalIgnoreCase);
        foreach (ImportIssue issue in issues)
            issuesByPath.TryAdd(issue.Path, issue);

        Dictionary<string, ReviewedMod> keepersByPath = FindKeepers(mods);

        IEnumerable<ModLeftOutFiles> query =
            from mod in mods
            select FindForMod(mod, issuesByPath, keepersByPath);

        return query.ToList();
    }

    // Its unused files, and its files left out of it that no mod keeps (those of a mod without a directory of its own).
    private static ModLeftOutFiles FindForMod(
        ReviewedMod mod,
        Dictionary<string, ImportIssue> issuesByPath,
        Dictionary<string, ReviewedMod> keepersByPath)
    {
        ProposedMod proposedMod = mod.ProposedMod;

        IEnumerable<LeftOutFile> unusedQuery =
            from path in proposedMod.UnusedFilePaths
            let sourcePath = proposedMod.GetUnusedFileSourcePath(path)
            select new LeftOutFile(path, FindIssue(issuesByPath, sourcePath, proposedMod.SourcePath));

        IEnumerable<LeftOutFile> leftOutQuery =
            from path in proposedMod.LeftOutFilePaths
            where !keepersByPath.ContainsKey(path)
            select new LeftOutFile(path, FindIssue(issuesByPath, path, proposedMod.SourcePath));

        IEnumerable<ReviewedMod> keeperQuery =
            from path in proposedMod.LeftOutFilePaths
            where keepersByPath.ContainsKey(path)
            select keepersByPath[path];

        List<LeftOutFile> unusedFiles = unusedQuery.ToList();
        List<LeftOutFile> leftOutFiles = leftOutQuery.ToList();
        List<ReviewedMod> leftOutFileKeepers = keeperQuery.ToList();

        return new ModLeftOutFiles(unusedFiles, leftOutFiles, leftOutFileKeepers);
    }

    // Each unused file on disk with the mod that keeps it.
    private static Dictionary<string, ReviewedMod> FindKeepers(IReadOnlyList<ReviewedMod> mods)
    {
        Dictionary<string, ReviewedMod> keepersByPath =
            new Dictionary<string, ReviewedMod>(StringComparer.OrdinalIgnoreCase);
        foreach (ReviewedMod mod in mods)
        {
            foreach (string path in mod.ProposedMod.UnusedFilePaths)
                keepersByPath.TryAdd(mod.ProposedMod.GetUnusedFileSourcePath(path), mod);
        }

        return keepersByPath;
    }

    // The importer's issue for the file, or for the directory above it within the mod's that it reported whole.
    private static ImportIssue? FindIssue(Dictionary<string, ImportIssue> issuesByPath, string path, string modPath)
    {
        for (string? current = path; current is not null; current = Path.GetDirectoryName(current))
        {
            if (issuesByPath.TryGetValue(current, out ImportIssue? issue))
                return issue;

            if (string.Equals(current, modPath, StringComparison.OrdinalIgnoreCase))
                break;
        }

        return null;
    }

    // A mod's unused files are its own, not left out: the files, by where they are on disk (an exported mod's lie in
    // its unused directory), and a directory in the mod's own directory that the importer reported whole, once the mod
    // keeps a file in it.
    private static bool IsKeptByMod(ImportIssue issue, IReadOnlyList<ProposedMod> mods)
    {
        string directoryPrefix = Path.TrimEndingDirectorySeparator(issue.Path) + Path.DirectorySeparatorChar;
        foreach (ProposedMod mod in mods)
        {
            string modPrefix = Path.TrimEndingDirectorySeparator(mod.SourcePath) + Path.DirectorySeparatorChar;
            if (!issue.Path.StartsWith(modPrefix, StringComparison.OrdinalIgnoreCase))
                continue;

            if (mod.UnusedFileSourcePaths.Any(IsIssuePathOrInIt))
                return true;
        }

        return false;

        bool IsIssuePathOrInIt(string path) =>
            string.Equals(path, issue.Path, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase);
    }
}
