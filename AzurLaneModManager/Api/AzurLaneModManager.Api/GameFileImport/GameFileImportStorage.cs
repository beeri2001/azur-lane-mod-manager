using System.Security.Cryptography;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.GameFileImport;

namespace AzurLaneModManager.Api.GameFileImport;

/// <summary>
/// Keeps the pending import: the game files the phone sent, at their target paths in <see cref="StorageLocations.GameFileImportDirectory"/>, until the desktop app has
///  downloaded and imported them.
/// There is no database: the directory is the import.
/// A file is written under a name of its own first and only takes its place once all of it arrived, so a transfer that breaks off never leaves part of a file where
///  the list would show it.
/// </summary>
public sealed class GameFileImportStorage
{
    private const string PartialFileSuffix = ".receiving";
    private const int CopyBufferSize = 81920;

    private static readonly char[] ForbiddenPathCharacters = ['\\', ':', '\0'];

    private readonly string _directory;

    public GameFileImportStorage(StorageLocations storageLocations)
    {
        _directory = Path.GetFullPath(storageLocations.GameFileImportDirectory);
    }

    /// <summary>
    /// Whether <paramref name="targetPath"/> is a plain relative path that may be stored: segments separated by '/', none of them empty, "." or "..", no '\' or ':',
    ///  and not ending like a file that is still arriving.
    /// </summary>
    public bool IsValidTargetPath(string targetPath)
    {
        if (string.IsNullOrEmpty(targetPath) || targetPath.IndexOfAny(ForbiddenPathCharacters) >= 0)
            return false;

        if (targetPath.EndsWith(PartialFileSuffix, StringComparison.OrdinalIgnoreCase))
            return false;

        return targetPath.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != "..");
    }

    /// <summary>
    /// Store a file the phone sent, hashing it while it is written; a file already stored at that path is replaced.
    /// Returns what was stored.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="targetPath"/> is not a valid target path (<see cref="IsValidTargetPath"/>).</exception>
    public async Task<GameFileImportReceipt> SaveAsync(string targetPath, Stream content, CancellationToken cancellationToken)
    {
        string path = GetFullPath(targetPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        string partialPath = path + PartialFileSuffix;
        long length = 0;

        try
        {
            await using (FileStream destination = File.Create(partialPath))
            {
                byte[] buffer = new byte[CopyBufferSize];
                int readCount;

                while ((readCount = await content.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    hash.AppendData(buffer, 0, readCount);
                    await destination.WriteAsync(buffer.AsMemory(0, readCount), cancellationToken);
                    length += readCount;
                }
            }

            File.Move(partialPath, path, overwrite: true);
        }
        catch
        {
            File.Delete(partialPath);

            throw;
        }

        return new GameFileImportReceipt { TargetPath = targetPath, Length = length, ContentHash = Convert.ToHexStringLower(hash.GetHashAndReset()) };
    }

    /// <summary>
    /// The files of the pending import, but for those still arriving.
    /// </summary>
    public IReadOnlyList<GameFileImportFile> List()
    {
        if (!Directory.Exists(_directory))
            return [];

        IEnumerable<GameFileImportFile> query =
            from path in Directory.EnumerateFiles(_directory, "*", SearchOption.AllDirectories)
            where !path.EndsWith(PartialFileSuffix, StringComparison.OrdinalIgnoreCase)
            select ToImportFile(new FileInfo(path));

        return query.ToList();
    }

    /// <summary>
    /// The full path of the stored file at <paramref name="targetPath"/>; null when there is none, or the path is not a valid target path.
    /// </summary>
    public string? FindFile(string targetPath)
    {
        if (!IsValidTargetPath(targetPath))
            return null;

        string path = GetFullPath(targetPath);

        return File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Delete each of <paramref name="files"/> that is still stored with the same size and time received, and then the directories that are left empty.
    /// A file the phone sent again since it was listed stays, and so does a path that is not a valid target path.
    /// </summary>
    /// <exception cref="IOException">A file could not be deleted (it is in use).</exception>
    public void Delete(IReadOnlyList<GameFileImportFile> files)
    {
        foreach (GameFileImportFile file in files)
        {
            string? path = FindFile(file.TargetPath);
            if (path is null)
                continue;

            GameFileImportFile stored = ToImportFile(new FileInfo(path));
            if (stored.Length == file.Length && stored.ReceivedAt == file.ReceivedAt)
                File.Delete(path);
        }

        DeleteEmptyDirectories(_directory);
    }

    // The path stays inside the directory: IsValidTargetPath lets no segment climb out.
    private string GetFullPath(string targetPath)
    {
        if (!IsValidTargetPath(targetPath))
            throw new ArgumentException($"'{targetPath}' is not a plain relative path.", nameof(targetPath));

        return Path.Combine([_directory, .. targetPath.Split('/')]);
    }

    private GameFileImportFile ToImportFile(FileInfo file) =>
        new GameFileImportFile
        {
            TargetPath = Path.GetRelativePath(_directory, file.FullName).Replace(Path.DirectorySeparatorChar, '/'),
            Length = file.Length,
            ReceivedAt = new DateTimeOffset(file.LastWriteTimeUtc)
        };

    // Every empty directory below directory; directory itself stays.
    private static void DeleteEmptyDirectories(string directory)
    {
        if (!Directory.Exists(directory))
            return;

        // Read in full first: the loop deletes some of them.
        foreach (string subdirectory in Directory.GetDirectories(directory))
        {
            DeleteEmptyDirectories(subdirectory);

            if (!Directory.EnumerateFileSystemEntries(subdirectory).Any())
                Directory.Delete(subdirectory);
        }
    }
}
