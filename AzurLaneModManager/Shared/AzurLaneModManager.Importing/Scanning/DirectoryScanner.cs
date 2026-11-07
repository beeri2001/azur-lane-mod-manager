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
        cancellationToken.ThrowIfCancellationRequested();

        DirectoryInfo directory = new DirectoryInfo(directoryPath);
        List<ScannedDirectory> subdirectories = [];
        List<ScannedFile> files = [];

        foreach (FileSystemInfo entry in directory.EnumerateFileSystemInfos())
        {
            if (entry is DirectoryInfo subdirectory)
                subdirectories.Add(Scan(subdirectory.FullName, cancellationToken));
            else if (entry is FileInfo file)
                files.Add(ReadFile(file));
        }

        subdirectories.Sort(CompareDirectories);
        files.Sort(CompareFiles);
        return new ScannedDirectory(directory.FullName, directory.Name, subdirectories, files);

        static int CompareDirectories(ScannedDirectory first, ScannedDirectory second) =>
            string.CompareOrdinal(first.Name, second.Name);
    }

    /// <summary>
    /// The directory that holds <paramref name="files"/>, with only those files in it, for planning chosen files.
    /// </summary>
    /// <param name="files">One or more files, all in the same directory.</param>
    internal ScannedDirectory ScanFiles(IReadOnlyList<FileInfo> files)
    {
        FileInfo firstFile = files[0];

        IEnumerable<ScannedFile> scannedFileQuery =
            from file in files
            select ReadFile(file);

        List<ScannedFile> scannedFiles = scannedFileQuery.ToList();

        scannedFiles.Sort(CompareFiles);
        return new ScannedDirectory(firstFile.DirectoryName!, firstFile.Directory!.Name, [], scannedFiles);
    }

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
