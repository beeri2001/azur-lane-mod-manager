using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Readers;

/// <summary>
/// What the mod-directory recognizers share: choosing the preview, and reporting everything in a mod directory that is not part of the mod.
/// </summary>
internal sealed class ModDirectoryReader
{
    /// <summary>
    /// The preview among the images directly in the directory: the largest file, which is the full-size artwork when a mod comes with a small "p.png" next to it.
    /// The mod details page shows the preview large, so the small one is not wanted, whatever its name.
    /// Null when the directory has no image.
    /// </summary>
    internal ScannedFile? ChoosePreview(ScannedDirectory directory) =>
        ChoosePreview(directory.Files);

    /// <summary>
    /// The preview among the images in <paramref name="files"/>, chosen as for a directory (<see cref="ChoosePreview(ScannedDirectory)"/>).
    /// </summary>
    internal ScannedFile? ChoosePreview(IEnumerable<ScannedFile> files)
    {
        IEnumerable<ScannedFile> query =
            from file in files
            where file.Kind == FileKind.Image
            orderby file.Length descending
            select file;

        return query.FirstOrDefault();
    }

    /// <summary>
    /// An issue for every image directly in the directory that is not <paramref name="preview"/>.
    /// </summary>
    internal void ReportUnusedImages(ScannedDirectory directory, ScannedFile? preview, ImportPlanBuilder plan) =>
        ReportUnusedImages(directory, preview is null ? [] : [preview], plan);

    /// <summary>
    /// An issue for every image directly in the directory that is none of the <paramref name="previews"/>.
    /// </summary>
    internal void ReportUnusedImages(ScannedDirectory directory, IReadOnlyCollection<ScannedFile> previews, ImportPlanBuilder plan)
    {
        IEnumerable<ScannedFile> query =
            from file in directory.Files
            where file.Kind == FileKind.Image
            where !previews.Contains(file)
            select file;

        foreach (ScannedFile unusedImage in query)
            plan.AddFileIssue(unusedImage, isInGameDirectory: false);
    }

    /// <summary>
    /// Issues for what is in a mod directory but not part of the mod: files that are not bundles in the directories with bundles, the directories without bundles (in
    ///  the game directories, and next to them), and the notes, archives and unknown files directly in the mod directory.
    /// The images and bundles directly in the mod directory are left to the caller.
    /// </summary>
    internal void ReportLeftovers(ModDirectoryShape shape, ImportPlanBuilder plan)
    {
        IEnumerable<ScannedFile> modDirectoryFileQuery =
            from file in shape.Directory.Files
            where file.Kind != FileKind.Bundle
            where file.Kind != FileKind.Image
            select file;

        List<ScannedDirectory> directoriesWithoutBundles = [.. shape.InnerDirectoriesWithoutBundles, .. shape.OtherDirectories];

        foreach (ScannedFile file in shape.OtherFiles)
            plan.AddFileIssue(file, isInGameDirectory: true);

        foreach (ScannedDirectory directory in directoriesWithoutBundles)
            plan.AddIssue(directory.Path, directory.HasAnyFileRecursive ? ImportIssueReason.NoBundles : ImportIssueReason.EmptyDirectory);

        foreach (ScannedFile file in modDirectoryFileQuery)
            plan.AddFileIssue(file, isInGameDirectory: false);
    }
}
