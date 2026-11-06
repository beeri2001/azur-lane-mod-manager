using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.MetadataFiles;

namespace AzurLaneModManager.Importing.Tests.Support;

/// <summary>
/// Checks an import plan against what a scenario expects.
/// The plan and the expectation are both written out as text and compared as a whole, so a failure shows every difference in one diff, the order included.
/// </summary>
internal static class ImportPlanAssert
{
    /// <summary>
    /// The plan holds exactly these mods and issues, in this order; every draft agrees with its mod's files; and every file in the tree is accounted for exactly once
    ///  (scenario 22).
    /// </summary>
    public static void Matches(DirectoryTreeBuilder tree, ImportPlan plan, IReadOnlyList<ExpectedMod> expectedMods, IReadOnlyList<ExpectedIssue> expectedIssues)
    {
        Assert.Equal(DescribeExpected(expectedMods, expectedIssues), DescribeActual(tree, plan));
        Assert.All(plan.Mods, AssertDraftAgreesWithFiles);
        AssertEveryFileAccountedForOnce(tree, plan);
    }

    /// <summary>
    /// Every file in the tree is in exactly one proposed mod (as a bundle, or as a preview, which several variants may share, or as the metadata file of a mod in the
    ///  suite's own format) or under exactly one issue's path.
    /// </summary>
    public static void AssertEveryFileAccountedForOnce(DirectoryTreeBuilder tree, ImportPlan plan)
    {
        IEnumerable<string> bundleQuery =
            from mod in plan.Mods
            from file in mod.Files
            select tree.GetRelativePath(file.SourcePath);

        List<string> bundles = bundleQuery.ToList();

        IEnumerable<string> previewQuery =
            from mod in plan.Mods
            where mod.PreviewImagePath is not null
            select tree.GetRelativePath(mod.PreviewImagePath!);

        HashSet<string> previews = previewQuery.ToHashSet();

        // A mod in the suite's own format is read from its metadata file.
        IEnumerable<string> metadataFileQuery =
            from mod in plan.Mods
            where mod.Layout == ModLayout.MetadataFile
            select tree.GetRelativePath(Path.Combine(mod.SourcePath, ModMetadataFile.FileName));

        HashSet<string> metadataFiles = metadataFileQuery.ToHashSet();

        List<string> problems = [];
        foreach (string filePath in tree.GetAllFiles())
        {
            int bundleCount = bundles.Count(bundle => bundle == filePath);
            int previewCount = previews.Contains(filePath) ? 1 : 0;
            int metadataFileCount = metadataFiles.Contains(filePath) ? 1 : 0;
            int issueCount = plan.Issues.Count(issue => Covers(tree.GetRelativePath(issue.Path), filePath));
            int count = bundleCount + previewCount + metadataFileCount + issueCount;

            if (count != 1)
                problems.Add($"{filePath}: in {bundleCount} mods as a bundle, {previewCount} as a preview, {metadataFileCount} as a metadata file, under {issueCount} issues");
        }

        Assert.Empty(problems);
    }

    private static bool Covers(string issuePath, string filePath) =>
        issuePath == "." || filePath == issuePath || filePath.StartsWith(issuePath + "/", StringComparison.Ordinal);

    private static void AssertDraftAgreesWithFiles(ProposedMod mod)
    {
        ModDraftStart draft = mod.ModDraft;

        IEnumerable<string> knownTargetQuery =
            from file in mod.Files
            where file.TargetPath is not null
            select file.TargetPath!;

        List<string> knownTargets = knownTargetQuery.ToList();

        Assert.Equal(knownTargets, draft.FilePaths);
        Assert.Equal(mod.PreviewImagePath is not null, draft.HasPreviewImage);

        // Only a mod in the suite's own format brings these, from its metadata file.
        if (mod.Layout == ModLayout.MetadataFile)
            return;

        Assert.Equal(string.Empty, draft.Description);
        Assert.Null(draft.Source);
        Assert.Empty(draft.Authors);
    }

    private static string DescribeExpected(IReadOnlyList<ExpectedMod> mods, IReadOnlyList<ExpectedIssue> issues)
    {
        List<string> lines = [];

        foreach (ExpectedMod mod in mods)
            AddModLines(lines, mod.Name, mod.Category, mod.SubCategory, mod.Tags, mod.ShipIds, mod.Layout, mod.Source, mod.Preview, mod.ManualReviewReasons, mod.Files, mod.NamedOtherwise, mod.LeftOut);

        foreach (ExpectedIssue issue in issues)
            AddIssueLine(lines, issue.Path, issue.Kind, issue.Reason, issue.Detail);

        return string.Join("\n", lines);
    }

    private static string DescribeActual(DirectoryTreeBuilder tree, ImportPlan plan)
    {
        List<string> lines = [];

        foreach (ProposedMod mod in plan.Mods)
        {
            ModDraftStart draft = mod.ModDraft;
            string? preview = mod.PreviewImagePath is null ? null : tree.GetRelativePath(mod.PreviewImagePath);

            IEnumerable<(string Source, string? Target)> fileQuery =
                from file in mod.Files
                select (tree.GetRelativePath(file.SourcePath), file.TargetPath);

            IEnumerable<string> namedOtherwiseQuery =
                from file in mod.Files
                where file.IsNamedOtherwise
                select tree.GetRelativePath(file.SourcePath);

            IEnumerable<string> leftOutQuery =
                from path in mod.LeftOutFilePaths
                select tree.GetRelativePath(path);

            List<(string Source, string? Target)> files = fileQuery.ToList();
            List<string> namedOtherwise = namedOtherwiseQuery.ToList();
            List<string> leftOut = leftOutQuery.ToList();

            AddModLines(lines, draft.Name, draft.Category, draft.SubCategory, draft.Tags, draft.ShipIds, mod.Layout, tree.GetRelativePath(mod.SourcePath), preview, mod.ManualReviewReasons, files, namedOtherwise, leftOut);
        }

        foreach (ImportIssue issue in plan.Issues)
            AddIssueLine(lines, tree.GetRelativePath(issue.Path), issue.Kind, issue.Reason, issue.Detail);

        return string.Join("\n", lines);
    }

    private static void AddModLines(List<string> lines, string name, string category, string? subCategory, IReadOnlyList<string> tags, IReadOnlyList<int> shipIds, ModLayout layout, string source, string? preview, IReadOnlyList<ManualReviewReason> manualReviewReasons, IReadOnlyList<(string Source, string? Target)> files, IReadOnlyList<string> namedOtherwise, IReadOnlyList<string> leftOut)
    {
        lines.Add($"Mod: {name}");
        lines.Add($"  Category: {category} / {subCategory ?? "-"}");
        lines.Add($"  Tags: {string.Join(", ", tags)}");
        lines.Add($"  Ships: {string.Join(", ", shipIds)}");
        lines.Add($"  Layout: {layout}");
        lines.Add($"  Source: {source}");
        lines.Add($"  Preview: {preview ?? "-"}");
        lines.Add($"  Manual review: {string.Join(", ", manualReviewReasons)}");

        foreach ((string fileSource, string? target) in files)
            lines.Add($"  File: {fileSource} -> {target ?? "?"}");

        lines.Add($"  Named otherwise: {string.Join(", ", namedOtherwise)}");
        lines.Add($"  Left out: {string.Join(", ", leftOut)}");
    }

    private static void AddIssueLine(List<string> lines, string path, ImportIssueKind kind, ImportIssueReason reason, string? detail) =>
        lines.Add($"Issue: {path}: {kind}, {reason}, {detail ?? "-"}");
}
