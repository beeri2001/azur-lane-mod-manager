using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// How much uploading a reviewed mod sends to the mod server (see <see cref="ModUploadService"/>), read from the files on this PC: its files, its unused files
///  when it keeps them, and its preview.
/// The card image created from the preview is left out: it is small, and the room kept free on the mod server's disk covers it.
/// </summary>
public sealed class UploadSizeReader
{
    /// <summary>
    /// The size in bytes of what uploading <paramref name="mod"/> sends.
    /// </summary>
    /// <exception cref="IOException">A file is gone or cannot be read.</exception>
    public long ReadSize(ReviewedMod mod)
    {
        IEnumerable<string> fileQuery =
            from file in mod.Files
            select file.SourcePath;

        IEnumerable<string> unusedFileQuery =
            from unusedFilePath in mod.Draft.UnusedFilePaths
            select mod.ProposedMod.GetUnusedFileSourcePath(unusedFilePath);

        List<string> sourcePaths = [.. fileQuery, .. unusedFileQuery];
        if (mod.ProposedMod.PreviewImagePath is string previewPath)
            sourcePaths.Add(previewPath);

        return sourcePaths.Sum(path => new FileInfo(path).Length);
    }
}
