using System.Security.Cryptography;
using AzurLaneModManager.Mods;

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
    private const string RenameTemporarySuffix = ".renaming";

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
    public Task<(string Hash, long Length)> SaveFileAsync(ModMetadata mod, string targetPath, Stream source, CancellationToken cancellationToken = default) =>
        SaveFileToAsync(GetFilePath(mod, targetPath), source, cancellationToken);

    /// <summary>
    /// Store the new content of a file for an edit of the mod, apart from the mod's own files (in its
    /// <see cref="ModDirectoryLayout.EditDirectoryName"/> directory) until <see cref="ApplyEdit"/>. Returns its SHA-256
    /// (lowercase hex) and length.
    /// </summary>
    public Task<(string Hash, long Length)> SaveEditFileAsync(ModMetadata mod, string targetPath, Stream source, CancellationToken cancellationToken = default) =>
        SaveFileToAsync(Path.Combine(GetEditDirectory(mod), ModDirectoryLayout.GetRelativeFilePath(targetPath)), source, cancellationToken);

    /// <summary>
    /// Copy the mod's preview image into its directory, named <see cref="ModDirectoryLayout.PreviewFileName"/> with an
    /// extension that matches what the image really is (the picture's own file name can say anything).
    /// </summary>
    public void SavePreview(ModMetadata mod, string sourcePath) =>
        CopyPreviewInto(GetModDirectory(mod), sourcePath);

    /// <summary>
    /// The same, reading the image from a stream (an upload). Only PNG and JPEG images are accepted (the phone's cards and the
    /// preview endpoint know no other type).
    /// </summary>
    /// <exception cref="InvalidDataException">The stream is not a PNG or a JPEG image. Nothing is stored.</exception>
    public Task SavePreviewAsync(ModMetadata mod, Stream source, CancellationToken cancellationToken = default) =>
        SavePreviewIntoAsync(GetModDirectory(mod), source, cancellationToken);

    /// <summary>
    /// Store the new preview image for an edit of the mod, apart from its own preview until <see cref="ApplyEdit"/>. Only
    /// PNG and JPEG images are accepted.
    /// </summary>
    /// <exception cref="InvalidDataException">The stream is not a PNG or a JPEG image. Nothing is stored.</exception>
    public Task SaveEditPreviewAsync(ModMetadata mod, Stream source, CancellationToken cancellationToken = default) =>
        SavePreviewIntoAsync(GetEditDirectory(mod), source, cancellationToken);

    /// <summary>
    /// Apply an edit to the mod's directory: the files stored for the edit replace or join the mod's files, the removed
    /// files are deleted, the preview is replaced or removed, and the directory takes the mod's new name. Every step
    /// checks whether it was done already, so after a failure (a file in use) the same edit can be applied again.
    /// </summary>
    /// <param name="mod">The mod as it is before the edit.</param>
    /// <param name="newName">The mod's name after the edit.</param>
    /// <param name="uploadedPaths">The game paths of the files stored for the edit.</param>
    /// <param name="removedPaths">The game paths of the mod's files the edit removes.</param>
    /// <param name="previewChange">What the edit does with the preview.</param>
    /// <exception cref="IOException">A file could not be moved or deleted (in use, for example).</exception>
    /// <exception cref="UnauthorizedAccessException">A file could not be moved or deleted.</exception>
    public void ApplyEdit(ModMetadata mod, string newName, IEnumerable<string> uploadedPaths, IEnumerable<string> removedPaths, ModPreviewChange previewChange)
    {
        string modDirectory = GetModDirectory(mod);
        string renamedDirectory = Path.Combine(_libraryDirectory, ModDirectoryLayout.GetDirectoryName(mod.Id, newName));

        // The rename is the last step, so a directory that has it already was edited completely on an earlier attempt.
        bool isRenamed = !string.Equals(modDirectory, renamedDirectory, StringComparison.Ordinal);
        if (isRenamed && !Directory.Exists(modDirectory) && Directory.Exists(renamedDirectory))
            return;

        string editDirectory = GetEditDirectory(mod);

        foreach (string removedPath in removedPaths)
        {
            string filePath = GetFilePath(mod, removedPath);
            if (File.Exists(filePath))
                File.Delete(filePath);
        }

        foreach (string uploadedPath in uploadedPaths)
        {
            string relativePath = ModDirectoryLayout.GetRelativeFilePath(uploadedPath);
            string storedPath = Path.Combine(editDirectory, relativePath);
            if (!File.Exists(storedPath))
                continue;

            string destinationPath = Path.Combine(modDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Move(storedPath, destinationPath, overwrite: true);
        }

        ApplyPreviewChange(mod, previewChange);
        DeleteEdit(mod);
        DeleteEmptyDirectories(modDirectory);

        if (isRenamed)
            RenameDirectory(modDirectory, renamedDirectory);
    }

    /// <summary>
    /// Copy a mod's files and preview into the directory of <paramref name="copy"/>, which must not exist yet. An edit in
    /// progress (its <see cref="ModDirectoryLayout.EditDirectoryName"/> directory) is not copied. When copying fails, what
    /// was copied so far is deleted.
    /// </summary>
    /// <exception cref="IOException">
    /// The copy's directory exists already, or a file could not be read or written.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">A file could not be read or written.</exception>
    public void CopyMod(ModMetadata mod, ModMetadata copy)
    {
        string modDirectory = GetModDirectory(mod);
        string copyDirectory = GetModDirectory(copy);

        if (Directory.Exists(copyDirectory))
            throw new IOException($"The directory '{Path.GetFileName(copyDirectory)}' is in use; delete the leftover directories first.");

        string editDirectory = GetEditDirectory(mod);
        try
        {
            Directory.CreateDirectory(copyDirectory);
            foreach (string filePath in Directory.EnumerateFiles(modDirectory, "*", SearchOption.AllDirectories))
            {
                if (filePath.StartsWith(editDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    continue;

                string destinationPath = Path.Combine(copyDirectory, Path.GetRelativePath(modDirectory, filePath));
                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
                File.Copy(filePath, destinationPath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            DeleteMod(copy);

            throw;
        }
    }

    /// <summary>
    /// Delete what was stored for an edit of the mod; the mod's own files are not touched.
    /// </summary>
    public void DeleteEdit(ModMetadata mod)
    {
        string editDirectory = GetEditDirectory(mod);

        if (Directory.Exists(editDirectory))
            Directory.Delete(editDirectory, recursive: true);
    }

    /// <summary>
    /// Whether a mod renamed to <paramref name="newName"/> would get a directory that something else already uses (a
    /// directory left over from an earlier mod, for example).
    /// </summary>
    public bool IsRenameBlocked(ModMetadata mod, string newName)
    {
        string modDirectory = GetModDirectory(mod);
        string renamedDirectory = Path.Combine(_libraryDirectory, ModDirectoryLayout.GetDirectoryName(mod.Id, newName));

        // Windows does not tell names apart by letter case, so a directory that only differs in case is the mod's own.
        return !string.Equals(modDirectory, renamedDirectory, StringComparison.OrdinalIgnoreCase) && Directory.Exists(renamedDirectory);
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

    private string GetEditDirectory(ModMetadata mod) =>
        Path.Combine(GetModDirectory(mod), ModDirectoryLayout.EditDirectoryName);

    // Copies the stream to the file while hashing it.
    private static async Task<(string Hash, long Length)> SaveFileToAsync(string destinationPath, Stream source, CancellationToken cancellationToken)
    {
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

    private void ApplyPreviewChange(ModMetadata mod, ModPreviewChange previewChange)
    {
        if (previewChange == ModPreviewChange.Remove)
        {
            DeletePreview(GetModDirectory(mod));

            return;
        }

        string? storedPreview = previewChange == ModPreviewChange.Replace ? ModDirectoryLayout.FindPreview(GetEditDirectory(mod)) : null;
        if (storedPreview is null)
            return;

        string modDirectory = GetModDirectory(mod);
        DeletePreview(modDirectory);
        File.Move(storedPreview, Path.Combine(modDirectory, Path.GetFileName(storedPreview)));
    }

    // Removing a mod's files can leave the directories they were in empty; those go too.
    private static void DeleteEmptyDirectories(string modDirectory)
    {
        IEnumerable<string> query =
            from directory in Directory.EnumerateDirectories(modDirectory, "*", SearchOption.AllDirectories)
            orderby directory.Length descending
            select directory;

        List<string> deepestFirst = query.ToList();

        foreach (string directory in deepestFirst)
        {
            if (!Directory.EnumerateFileSystemEntries(directory).Any())
                Directory.Delete(directory);
        }
    }

    // A rename that only changes letter case goes through a temporary name, which Windows needs to see a change at all.
    private static void RenameDirectory(string modDirectory, string renamedDirectory)
    {
        if (!string.Equals(modDirectory, renamedDirectory, StringComparison.OrdinalIgnoreCase))
        {
            Directory.Move(modDirectory, renamedDirectory);

            return;
        }

        string temporaryDirectory = modDirectory + RenameTemporarySuffix;
        Directory.Move(modDirectory, temporaryDirectory);
        Directory.Move(temporaryDirectory, renamedDirectory);
    }

    private static async Task SavePreviewIntoAsync(string directory, Stream source, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);

        // Not named "preview.*", so that it is never taken for a stored preview while it is being written.
        string temporaryPath = Path.Combine(directory, UploadedPreviewTemporaryName);

        try
        {
            await using (FileStream destination = File.Create(temporaryPath))
                await source.CopyToAsync(destination, cancellationToken);

            if (DetectKnownExtension(temporaryPath) is null)
                throw new InvalidDataException("The preview must be a PNG or a JPEG image.");

            CopyPreviewInto(directory, temporaryPath);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static void CopyPreviewInto(string directory, string sourcePath)
    {
        Directory.CreateDirectory(directory);

        DeletePreview(directory);
        File.Copy(sourcePath, Path.Combine(directory, ModDirectoryLayout.PreviewFileName + DetectExtension(sourcePath)), overwrite: true);
    }

    private static void DeletePreview(string directory)
    {
        string? existingPreview = ModDirectoryLayout.FindPreview(directory);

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
