using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Scanning;

/// <summary>
/// The planner's one walk: reads every directory once, recording each file's name, size and <see cref="FileKind"/>.
/// It never opens a file.
/// </summary>
internal sealed class DirectoryScanner
{
    private static readonly Dictionary<string, FileKind> KindsByExtension = new Dictionary<string, FileKind>(StringComparer.OrdinalIgnoreCase)
    {
        [ImportingConstants.FileExtensions.Png] = FileKind.Image,
        [ImportingConstants.FileExtensions.Jpg] = FileKind.Image,
        [ImportingConstants.FileExtensions.Jpeg] = FileKind.Image,
        [ImportingConstants.FileExtensions.Webp] = FileKind.Image,
        [ImportingConstants.FileExtensions.Text] = FileKind.Note,
        [ImportingConstants.FileExtensions.Ini] = FileKind.Note,
        [ImportingConstants.FileExtensions.Markdown] = FileKind.Note,
        [ImportingConstants.FileExtensions.Rar] = FileKind.Archive,
        [ImportingConstants.FileExtensions.SevenZip] = FileKind.Archive,
        [ImportingConstants.FileExtensions.Zip] = FileKind.Archive
    };

    /// <summary>
    /// Reads the directory at <paramref name="directoryPath"/> and everything under it.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    internal ScannedDirectory Scan(string directoryPath, CancellationToken cancellationToken)
    {
        DirectoryInfo directory = new DirectoryInfo(directoryPath);

        return ScanSelection(directory, directory.GetFileSystemInfos(), cancellationToken);
    }

    /// <summary>
    /// The <paramref name="directory"/> with only the chosen <paramref name="items"/> in it, each directory among them with everything under it.
    /// </summary>
    /// <param name="directory">The directory that holds the items.</param>
    /// <param name="items">Files and directories in <paramref name="directory"/>.</param>
    /// <param name="cancellationToken">Cancels the scan.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    internal ScannedDirectory ScanSelection(DirectoryInfo directory, IReadOnlyList<FileSystemInfo> items, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        List<ScannedDirectory> subdirectories = [];
        List<ScannedFile> files = [];

        foreach (FileSystemInfo item in items)
        {
            if (item is DirectoryInfo subdirectory)
                subdirectories.Add(Scan(subdirectory.FullName, cancellationToken));
            else if (item is FileInfo file)
                files.Add(ReadFile(file));
        }

        subdirectories.Sort(CompareDirectories);
        files.Sort(CompareFiles);
        return new ScannedDirectory(directory.FullName, directory.Name, subdirectories, files);
    }

    private static int CompareDirectories(ScannedDirectory first, ScannedDirectory second) =>
        string.CompareOrdinal(first.Name, second.Name);

    private static int CompareFiles(ScannedFile first, ScannedFile second) =>
        string.CompareOrdinal(first.Name, second.Name);

    private static ScannedFile ReadFile(FileInfo file) =>
        new ScannedFile(file.FullName, file.Name, GetKind(file), file.Length);

    private static FileKind GetKind(FileInfo file)
    {
        string extension = file.Extension;

        if (extension.Length == 0)
            return file.Length > 0 ? FileKind.Bundle : FileKind.Other;

        return KindsByExtension.GetValueOrDefault(extension, FileKind.Other);
    }
}
