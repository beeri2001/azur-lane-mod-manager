using System.Security.Cryptography;
using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Keeps the mods' files in the library directory, one directory per mod (see <see cref="ModDirectoryLayout"/>): the files at
/// their game paths relative to the game's AssetBundles directory, and the preview image next to them. Nothing here
/// depends on where a file goes in the game, and a mod's directory can be moved as a whole.
/// </summary>
public sealed class ModLibraryStorage
{
    /// <summary>
    /// How long nothing must have written to a directory that no mod points to before it counts as stale.
    /// </summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

    private const int CopyBufferSize = 81920;
    private const string UploadedPreviewTemporaryName = "uploaded-image.tmp";

    private readonly string _libraryDirectory;

    public ModLibraryStorage(StorageLocations storageLocations)
    {
        _libraryDirectory = Path.GetFullPath(storageLocations.ModLibraryDirectory);

        Directory.CreateDirectory(_libraryDirectory);
    }

    /// <summary>
    /// The directory of a mod (which may not exist yet).
    /// </summary>
    public string GetModDirectory(ModMetadata mod) =>
        Path.Combine(_libraryDirectory, ModDirectoryLayout.GetDirectoryName(mod.Id, mod.Name));

    /// <summary>
    /// Copy a file into the mod's directory while hashing it, and return its SHA-256 (lowercase hex) and length.
    /// </summary>
    public async Task<(string Hash, long Length)> SaveFileAsync(ModMetadata mod, string targetPath, string sourcePath, CancellationToken cancellationToken = default)
    {
        await using FileStream source = File.OpenRead(sourcePath);

        return await SaveFileAsync(mod, targetPath, source, cancellationToken);
    }

    /// <summary>
    /// The same, reading the file from a stream (an upload). A file that is already stored under that path is replaced.
    /// </summary>
    public async Task<(string Hash, long Length)> SaveFileAsync(ModMetadata mod, string targetPath, Stream source, CancellationToken cancellationToken = default)
    {
        string destinationPath = GetFilePath(mod, targetPath);
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long length = 0;

        await using (FileStream destination = File.Create(destinationPath))
        {
            byte[] buffer = new byte[CopyBufferSize];
            int readCount;

            while ((readCount = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                hash.AppendData(buffer, 0, readCount);
                await destination.WriteAsync(buffer.AsMemory(0, readCount), cancellationToken);
                length += readCount;
            }
        }

        return (Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(), length);
    }

    /// <summary>
    /// Copy the mod's preview image into its directory, named <see cref="ModDirectoryLayout.PreviewFileName"/> with an
    /// extension that matches what the image really is (the picture's own file name can say anything).
    /// </summary>
    public void SavePreview(ModMetadata mod, string sourcePath)
    {
        string modDirectory = GetModDirectory(mod);
        Directory.CreateDirectory(modDirectory);

        DeletePreview(mod);
        File.Copy(sourcePath, Path.Combine(modDirectory, ModDirectoryLayout.PreviewFileName + DetectExtension(sourcePath)), overwrite: true);
    }

    /// <summary>
    /// The same, reading the image from a stream (an upload). Only PNG and JPEG images are accepted (the phone's cards and the
    /// preview endpoint know no other type).
    /// </summary>
    /// <exception cref="InvalidDataException">The stream is not a PNG or a JPEG image. Nothing is stored.</exception>
    public async Task SavePreviewAsync(ModMetadata mod, Stream source, CancellationToken cancellationToken = default)
    {
        string modDirectory = GetModDirectory(mod);
        Directory.CreateDirectory(modDirectory);

        // Not named "preview.*", so that it is never taken for a stored preview while it is being written.
        string temporaryPath = Path.Combine(modDirectory, UploadedPreviewTemporaryName);

        try
        {
            await using (FileStream destination = File.Create(temporaryPath))
                await source.CopyToAsync(destination, cancellationToken);

            if (DetectKnownExtension(temporaryPath) is null)
                throw new InvalidDataException("The preview must be a PNG or a JPEG image.");

            SavePreview(mod, temporaryPath);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    /// <summary>
    /// The stored file's path, or null when it is not in the library (a path that would leave the mod's directory is never
    /// in the library).
    /// </summary>
    public string? FindFile(ModMetadata mod, ModFile file)
    {
        try
        {
            string path = GetFilePath(mod, file.TargetPath);

            return File.Exists(path) ? path : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    public string? FindPreview(ModMetadata mod) =>
        ModDirectoryLayout.FindPreview(GetModDirectory(mod));

    /// <summary>
    /// Delete the mod's whole directory: its files and its preview.
    /// </summary>
    public void DeleteMod(ModMetadata mod)
    {
        string modDirectory = GetModDirectory(mod);

        if (Directory.Exists(modDirectory))
            Directory.Delete(modDirectory, recursive: true);
    }

    /// <summary>
    /// The stale directories: directories directly inside the library that none of the given mods point to (the mods of the
    /// catalog and the drafts) and that nothing has written to for <see cref="StaleAfter"/>. A directory written to more
    /// recently may belong to an import that is still running (its directory exists before its catalog entry does), so it is
    /// left alone. This is the one place that says what is stale: what it returns is exactly what
    /// <see cref="DeleteStaleDirectory"/> is meant to delete.
    /// </summary>
    public IReadOnlyList<StaleDirectory> FindStaleDirectories(IEnumerable<ModMetadata> mods)
    {
        HashSet<string> modDirectories = mods
            .Select(GetModDirectory)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        DateTime staleBefore = DateTime.UtcNow - StaleAfter;

        IEnumerable<StaleDirectory> query =
            from directory in Directory.EnumerateDirectories(_libraryDirectory)
            where !modDirectories.Contains(directory)
            where GetLastWriteTimeUtc(directory) < staleBefore
            select DescribeDirectory(directory);

        return query.ToList();
    }

    /// <summary>
    /// Delete a stale directory with everything in it. Only a directory directly inside the library is deleted.
    /// </summary>
    public void DeleteStaleDirectory(StaleDirectory staleDirectory)
    {
        string? parentDirectory = Path.GetDirectoryName(staleDirectory.FullPath);
        if (!string.Equals(parentDirectory, Path.TrimEndingDirectorySeparator(_libraryDirectory), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"'{staleDirectory.FullPath}' is not a directory directly inside the mod library.");

        Directory.Delete(staleDirectory.FullPath, recursive: true);
    }

    // The newest write to the directory itself or to anything inside it.
    private static DateTime GetLastWriteTimeUtc(string directory) =>
        new DirectoryInfo(directory)
            .EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .Select(entry => entry.LastWriteTimeUtc)
            .Append(Directory.GetLastWriteTimeUtc(directory))
            .Max();

    private static StaleDirectory DescribeDirectory(string directory)
    {
        FileInfo[] files = new DirectoryInfo(directory).GetFiles("*", SearchOption.AllDirectories);

        return new StaleDirectory(directory, files.Length, files.Sum(file => file.Length));
    }

    private void DeletePreview(ModMetadata mod)
    {
        string? existingPreview = FindPreview(mod);

        if (existingPreview is not null)
            File.Delete(existingPreview);
    }

    // A path that would leave the mod's directory is refused (ModDirectoryLayout throws InvalidDataException).
    private string GetFilePath(ModMetadata mod, string targetPath) =>
        Path.Combine(GetModDirectory(mod), ModDirectoryLayout.GetRelativeFilePath(targetPath));

    // PNG and JPEG are recognised by their first bytes; anything else keeps the extension it had.
    private static string DetectExtension(string imagePath)
    {
        string? knownExtension = DetectKnownExtension(imagePath);
        if (knownExtension is not null)
            return knownExtension;

        string ownExtension = Path.GetExtension(imagePath);

        return ownExtension.Length > 0 ? ownExtension.ToLowerInvariant() : ModDirectoryLayout.GetPreviewExtension(null);
    }

    // The extension of a PNG or JPEG image, told from its first bytes, or null for anything else.
    private static string? DetectKnownExtension(string imagePath)
    {
        byte[] header = new byte[4];
        using FileStream stream = File.OpenRead(imagePath);
        int readCount = stream.Read(header, 0, header.Length);

        if (readCount == header.Length && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return ModDirectoryLayout.GetPreviewExtension("image/png");

        if (readCount >= 2 && header[0] == 0xFF && header[1] == 0xD8)
            return ModDirectoryLayout.GetPreviewExtension("image/jpeg");

        return null;
    }
}
