using System.Security.Cryptography;
using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Keeps the mods' files in the library folder, one folder per mod (see <see cref="ModFolderLayout"/>): the files at their
/// game paths relative to <c>AssetBundles</c>, and the preview image next to them. Nothing here depends on where a file
/// goes in the game, and a mod's folder can be moved as a whole.
/// </summary>
public sealed class ModLibraryStorage
{
    private const int CopyBufferSize = 81920;

    private readonly string _libraryFolder;

    public ModLibraryStorage(StorageLocations storageLocations)
    {
        _libraryFolder = Path.GetFullPath(storageLocations.ModLibraryDirectory);

        Directory.CreateDirectory(_libraryFolder);
    }

    /// <summary>
    /// The folder of a mod (which may not exist yet).
    /// </summary>
    public string GetModFolder(Mod mod)
    {
        return Path.Combine(_libraryFolder, ModFolderLayout.GetFolderName(mod.Id, mod.Name));
    }

    /// <summary>
    /// Copy a file into the mod's folder while hashing it, and return its SHA-256 (lowercase hex) and length.
    /// </summary>
    public async Task<(string Hash, long Length)> SaveFileAsync(Mod mod, string targetPath, string sourcePath, CancellationToken cancellationToken = default)
    {
        string destinationPath = GetFilePath(mod, targetPath);
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long length = 0;

        await using (FileStream source = File.OpenRead(sourcePath))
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
    /// Copy the mod's preview image into its folder, named <c>preview</c> with an extension that matches what the image
    /// really is (the picture's own file name can say anything).
    /// </summary>
    public void SavePreview(Mod mod, string sourcePath)
    {
        string modFolder = GetModFolder(mod);
        Directory.CreateDirectory(modFolder);

        DeletePreview(mod);
        File.Copy(sourcePath, Path.Combine(modFolder, ModFolderLayout.PreviewFileName + DetectExtension(sourcePath)), overwrite: true);
    }

    /// <summary>
    /// The stored file's path, or null when it is not in the library (a path that would leave the mod's folder is never
    /// in the library).
    /// </summary>
    public string? FindFile(Mod mod, ModFile file)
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

    public string? FindPreview(Mod mod)
    {
        return ModFolderLayout.FindPreview(GetModFolder(mod));
    }

    /// <summary>
    /// Delete the mod's whole folder: its files and its preview.
    /// </summary>
    public void DeleteMod(Mod mod)
    {
        string modFolder = GetModFolder(mod);

        if (Directory.Exists(modFolder))
            Directory.Delete(modFolder, recursive: true);
    }

    private void DeletePreview(Mod mod)
    {
        string? existingPreview = FindPreview(mod);

        if (existingPreview is not null)
            File.Delete(existingPreview);
    }

    // A path that would leave the mod's folder is refused (ModFolderLayout throws InvalidDataException).
    private string GetFilePath(Mod mod, string targetPath)
    {
        return Path.Combine(GetModFolder(mod), ModFolderLayout.GetRelativeFilePath(targetPath));
    }

    // PNG and JPEG are recognised by their first bytes; anything else keeps the extension it had.
    private static string DetectExtension(string imagePath)
    {
        byte[] header = new byte[4];
        using FileStream stream = File.OpenRead(imagePath);
        int readCount = stream.Read(header, 0, header.Length);

        if (readCount == header.Length && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return ModFolderLayout.GetPreviewExtension("image/png");

        if (readCount >= 2 && header[0] == 0xFF && header[1] == 0xD8)
            return ModFolderLayout.GetPreviewExtension("image/jpeg");

        string ownExtension = Path.GetExtension(imagePath);

        return ownExtension.Length > 0 ? ownExtension.ToLowerInvariant() : ModFolderLayout.GetPreviewExtension(null);
    }
}
