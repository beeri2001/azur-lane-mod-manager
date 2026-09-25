using System.Security.Cryptography;

namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Keeps the mod files' bytes in a flat folder keyed by <c>ModFile.Id</c>, and one preview image per mod keyed by
/// <c>Mod.Id</c>, in the folders the <see cref="StorageLocations"/> name. Nothing here depends on where a file goes
/// in the game.
/// </summary>
public sealed class ModLibraryStorage
{
    private const int CopyBufferSize = 81920;

    private readonly string _filesFolder;
    private readonly string _previewsFolder;

    public ModLibraryStorage(StorageLocations storageLocations)
    {
        _filesFolder = storageLocations.ModFilesDirectory;
        _previewsFolder = storageLocations.PreviewImagesDirectory;

        Directory.CreateDirectory(_filesFolder);
        Directory.CreateDirectory(_previewsFolder);
    }

    /// <summary>
    /// Copy a file into the library while hashing it, and return its SHA-256 (lowercase hex) and length.
    /// </summary>
    public async Task<(string Hash, long Length)> SaveFileAsync(Guid fileId, string sourcePath, CancellationToken cancellationToken = default)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long length = 0;

        await using (FileStream source = File.OpenRead(sourcePath))
        await using (FileStream destination = File.Create(GetFilePath(fileId)))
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

    public void SavePreview(Guid modId, string sourcePath)
    {
        File.Copy(sourcePath, GetPreviewPath(modId), overwrite: true);
    }

    /// <summary>
    /// The stored file's path, or null when it is not in the library.
    /// </summary>
    public string? FindFile(Guid fileId)
    {
        string path = GetFilePath(fileId);

        return File.Exists(path) ? path : null;
    }

    public string? FindPreview(Guid modId)
    {
        string path = GetPreviewPath(modId);

        return File.Exists(path) ? path : null;
    }

    public void DeleteFile(Guid fileId)
    {
        File.Delete(GetFilePath(fileId));
    }

    public void DeletePreview(Guid modId)
    {
        File.Delete(GetPreviewPath(modId));
    }

    private string GetFilePath(Guid fileId)
    {
        return Path.Combine(_filesFolder, fileId.ToString("N"));
    }

    private string GetPreviewPath(Guid modId)
    {
        return Path.Combine(_previewsFolder, modId.ToString("N"));
    }
}
