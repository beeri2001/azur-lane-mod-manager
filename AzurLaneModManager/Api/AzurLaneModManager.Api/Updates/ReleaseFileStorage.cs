using System.Security.Cryptography;
using AzurLaneModManager.Api.Storage;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// The files of the latest release the Api downloaded, in the "Files" directory of <see cref="StorageLocations.UpdatesDirectory"/>.
/// Each file is named by its SHA-256 digest, so only the file the latest release lists is ever found for it, never one of an older release.
/// A file being downloaded is named by its digest with <see cref="DownloadingExtension"/> until it is checked.
/// </summary>
public sealed class ReleaseFileStorage
{
    private const string FilesDirectoryName = "Files";
    private const string DownloadingExtension = ".downloading";

    private readonly string _directory;

    public ReleaseFileStorage(StorageLocations storageLocations)
    {
        // Full, since a file is served by its path, which must be rooted.
        _directory = Path.GetFullPath(Path.Combine(storageLocations.UpdatesDirectory, FilesDirectoryName));
    }

    /// <summary>
    /// Where the file with the digest <paramref name="sha256"/> is kept once it is downloaded and checked.
    /// </summary>
    public string GetPath(string sha256) =>
        Path.Combine(_directory, sha256);

    /// <summary>
    /// Where the file with the digest <paramref name="sha256"/> is written while it is downloaded.
    /// </summary>
    public string GetDownloadingPath(string sha256) =>
        GetPath(sha256) + DownloadingExtension;

    /// <summary>
    /// Whether the file is kept, with the size and the digest the release lists; a file that cannot be read counts as not kept, so it is downloaded again.
    /// The whole file is read, since a power cut can leave a file of the right size whose content never reached the disk.
    /// </summary>
    public bool Has(GitHubReleaseFile file)
    {
        try
        {
            FileInfo kept = new FileInfo(GetPath(file.Sha256));
            if (!kept.Exists || kept.Length != file.Size)
                return false;

            using FileStream stream = kept.OpenRead();
            return Convert.ToHexStringLower(SHA256.HashData(stream)) == file.Sha256;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Creates the directory, so a download can be written into it.
    /// </summary>
    /// <exception cref="IOException">The directory could not be created.</exception>
    /// <exception cref="UnauthorizedAccessException">The Api may not create the directory.</exception>
    public void CreateDirectory() =>
        Directory.CreateDirectory(_directory);

    /// <summary>
    /// Deletes every file but the kept files with the digests in <paramref name="keptDigests"/>, and the downloads with the digests in <paramref name="downloadingDigests"/>
    ///  (also when they were just moved into place).
    /// </summary>
    /// <returns>The files that could not be deleted, such as a file an app is still downloading on Windows.</returns>
    /// <exception cref="IOException">The directory could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The Api may not read the directory.</exception>
    public IReadOnlyList<string> DeleteAllBut(IReadOnlySet<string> keptDigests, IReadOnlySet<string> downloadingDigests)
    {
        if (!Directory.Exists(_directory))
            return [];

        List<string> notDeleted = [];
        foreach (string path in Directory.EnumerateFiles(_directory))
        {
            string name = Path.GetFileName(path);
            if (keptDigests.Contains(name) || downloadingDigests.Contains(name))
                continue;
            if (name.EndsWith(DownloadingExtension, StringComparison.Ordinal) && downloadingDigests.Contains(name[..^DownloadingExtension.Length]))
                continue;

            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                notDeleted.Add(path);
            }
        }

        return notDeleted;
    }
}
