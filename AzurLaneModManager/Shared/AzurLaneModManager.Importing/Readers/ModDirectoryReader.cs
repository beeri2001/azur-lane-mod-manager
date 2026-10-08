using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Readers;

/// <summary>
/// What the mod-directory recognizers share: choosing the preview, and reporting everything in a mod directory that is
/// not part of the mod.
/// </summary>
internal sealed class ModDirectoryReader
{
    /// <summary>
    /// The preview among the images directly in the directory: one named "p", "preview" or "*-pic" wins, otherwise the
    /// smallest (the preview is fetched for every mod when syncing to the phone). Null when the directory has no image.
    /// </summary>
    internal ScannedFile? ChoosePreview(ScannedDirectory directory)
    {
        IEnumerable<ScannedFile> query =
            from file in directory.Files
            where file.Kind == FileKind.Image
            orderby IsNamedLikePreview(file) descending, file.Length
            select file;

        return query.FirstOrDefault();
    }

    /// <summary>
    /// An issue for every image directly in the directory that is not <paramref name="preview"/>.
    /// </summary>
    internal void ReportUnusedImages(ScannedDirectory directory, ScannedFile? preview, ImportPlanBuilder plan)
    {
        IEnumerable<ScannedFile> query =
            from file in directory.Files
            where file.Kind == FileKind.Image
            where file != preview
            select file;

        List<ScannedFile> unusedImages = query.ToList();

        foreach (ScannedFile unusedImage in unusedImages)
            plan.AddFileIssue(unusedImage, isInGameDirectory: false);
    }

    /// <summary>
    /// Issues for what is in a valid mod directory but not part of the mod: files in the game directories that are not
    /// bundles, the directories without bundles (in the game directories, and next to them), and the notes, archives and
    /// unknown files directly in the mod directory. The images and bundles directly in the mod directory are left to the
    /// caller.
    /// </summary>
    internal void ReportLeftovers(ModDirectoryShape shape, ImportPlanBuilder plan)
    {
        IEnumerable<ScannedDirectory> directoryInGameDirectoryQuery =
            from gameDirectory in shape.GameDirectories
            from subdirectory in gameDirectory.Directories
            select subdirectory;

        IEnumerable<ScannedFile> modDirectoryFileQuery =
            from file in shape.Directory.Files
            where file.Kind != FileKind.Bundle
            where file.Kind != FileKind.Image
            select file;

        List<ScannedDirectory> directoriesWithoutBundles = [.. directoryInGameDirectoryQuery, .. shape.OtherDirectories];
        List<ScannedFile> modDirectoryFiles = modDirectoryFileQuery.ToList();

        foreach (ScannedFile file in shape.OtherFiles)
            plan.AddFileIssue(file, isInGameDirectory: true);

        // A valid mod directory has bundles only in its game directories, so every other directory in it has none.
        foreach (ScannedDirectory directory in directoriesWithoutBundles)
            plan.AddIssue(directory.Path, directory.HasAnyFileRecursive ? ImportIssueReason.NoBundles : ImportIssueReason.EmptyDirectory);

        foreach (ScannedFile file in modDirectoryFiles)
            plan.AddFileIssue(file, isInGameDirectory: false);
    }

    // "p.png", "preview.png" and "chicheng_6_rw-pic.png" are previews.
    private static bool IsNamedLikePreview(ScannedFile image)
    {
        string name = Path.GetFileNameWithoutExtension(image.Name);

        return name.Equals(ImportingConstants.PreviewNames.P, StringComparison.OrdinalIgnoreCase)
            || name.Equals(ImportingConstants.PreviewNames.Preview, StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(ImportingConstants.PreviewNames.PicSuffix, StringComparison.OrdinalIgnoreCase);
    }
}
