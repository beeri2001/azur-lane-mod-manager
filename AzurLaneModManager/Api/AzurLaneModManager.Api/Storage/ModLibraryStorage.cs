using System.Security.Cryptography;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Keeps the mods' files in the library directory, one directory per mod (see <see cref="ModDirectoryLayout"/>): the files at their game paths relative to the
///  game's AssetBundles directory, the preview and the card image next to them, and the unused files in a directory of their own.
/// Nothing here depends on where a file goes in the game, and a mod's directory can be moved as a whole.
/// </summary>
public sealed class ModLibraryStorage
{
    /// <summary>
    /// How long nothing must have written to a directory that no mod points to before it counts as stale.
    /// </summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

    private const int CopyBufferSize = 81920;
    private const string UploadedImageTemporaryName = "uploaded-{0}.tmp";
    private const string RenameTemporarySuffix = ".renaming";
    private const string PartialFileExtension = ".receiving";

    private readonly ModDirectoryLayout _modDirectoryLayout;
    private readonly string _libraryDirectory;

    public ModLibraryStorage(StorageLocations storageLocations, ModDirectoryLayout modDirectoryLayout)
    {
        _modDirectoryLayout = modDirectoryLayout;
        _libraryDirectory = Path.GetFullPath(storageLocations.ModLibraryDirectory);

        Directory.CreateDirectory(_libraryDirectory);
    }

    /// <summary>
    /// The directory of a mod (which may not exist yet).
    /// </summary>
    public string GetModDirectory(ModMetadata mod) =>
        Path.Combine(_libraryDirectory, _modDirectoryLayout.GetDirectoryName(mod.Id, mod.Name));

    /// <summary>
    /// Copy a file into the mod's directory while hashing it, and return its SHA-256 (lowercase hex) and length.
    /// </summary>
    public async Task<(string Hash, long Length)> SaveFileAsync(ModMetadata mod, string targetPath, string sourcePath, CancellationToken cancellationToken = default)
    {
        await using FileStream source = File.OpenRead(sourcePath);

        return await SaveFileAsync(mod, targetPath, source, cancellationToken);
    }

    /// <summary>
    /// The same, reading the file from a stream (an upload).
    /// A file that is already stored under that path is replaced.
    /// </summary>
    public Task<(string Hash, long Length)> SaveFileAsync(ModMetadata mod, string targetPath, Stream source, CancellationToken cancellationToken = default) =>
        SaveFileToAsync(GetFilePath(mod, targetPath), source, cancellationToken);

    /// <summary>
    /// Store one of the mod's unused files (an upload) in its <see cref="ModDirectoryNames.UnusedDirectoryName"/> directory at <paramref name="path"/>, while hashing it.
    /// A file that is already stored under that path is replaced.
    /// </summary>
    /// <exception cref="InvalidDataException">The path would leave the directory.</exception>
    public Task<(string Hash, long Length)> SaveUnusedFileAsync(ModMetadata mod, string path, Stream source, CancellationToken cancellationToken = default) =>
        SaveFileToAsync(GetUnusedFilePath(mod, path), source, cancellationToken);

    /// <summary>
    /// Store the new content of a file for an edit of the mod, apart from the mod's own files (in its <see cref="ModDirectoryNames.EditDirectoryName"/> directory)
    ///  until <see cref="ApplyEdit"/>.
    /// Returns its SHA-256 (lowercase hex) and length.
    /// </summary>
    public Task<(string Hash, long Length)> SaveEditFileAsync(ModMetadata mod, string targetPath, Stream source, CancellationToken cancellationToken = default) =>
        SaveFileToAsync(Path.Combine(GetEditDirectory(mod), _modDirectoryLayout.GetRelativeFilePath(targetPath)), source, cancellationToken);

    /// <summary>
    /// Store the content of an unused file for an edit of the mod, apart from the mod's own unused files until <see cref="ApplyEdit"/>.
    /// Returns its SHA-256 (lowercase hex) and length.
    /// </summary>
    /// <exception cref="InvalidDataException">The path would leave the directory.</exception>
    public Task<(string Hash, long Length)> SaveEditUnusedFileAsync(ModMetadata mod, string path, Stream source, CancellationToken cancellationToken = default) =>
        SaveFileToAsync(Path.Combine(GetEditDirectory(mod), _modDirectoryLayout.GetRelativeUnusedFilePath(path)), source, cancellationToken);

    /// <summary>
    /// Copy the mod's preview image into its directory, named <see cref="ModDirectoryNames.PreviewFileName"/> with an extension that matches what the image really is
    ///  (the picture's own file name can say anything).
    /// </summary>
    public void SavePreview(ModMetadata mod, string sourcePath) =>
        CopyImageInto(GetModDirectory(mod), ModDirectoryNames.PreviewFileName, sourcePath);

    /// <summary>
    /// The same, reading the image from a stream (an upload).
    /// Only PNG and JPEG images are accepted (the phone's cards and the preview endpoint know no other type).
    /// </summary>
    /// <exception cref="InvalidDataException">The stream is not a PNG or a JPEG image. Nothing is stored.</exception>
    public Task SavePreviewAsync(ModMetadata mod, Stream source, CancellationToken cancellationToken = default) =>
        SaveImageIntoAsync(GetModDirectory(mod), ModDirectoryNames.PreviewFileName, source, cancellationToken);

    /// <summary>
    /// Store the new preview image for an edit of the mod, apart from its own preview until <see cref="ApplyEdit"/>.
    /// Only PNG and JPEG images are accepted.
    /// </summary>
    /// <exception cref="InvalidDataException">The stream is not a PNG or a JPEG image. Nothing is stored.</exception>
    public Task SaveEditPreviewAsync(ModMetadata mod, Stream source, CancellationToken cancellationToken = default) =>
        SaveImageIntoAsync(GetEditDirectory(mod), ModDirectoryNames.PreviewFileName, source, cancellationToken);

    /// <summary>
    /// Store the mod's card image (an upload) in its directory, named <see cref="ModDirectoryNames.CardImageFileName"/> with the right extension.
    /// Only PNG and JPEG images are accepted.
    /// </summary>
    /// <exception cref="InvalidDataException">The stream is not a PNG or a JPEG image. Nothing is stored.</exception>
    public Task SaveCardImageAsync(ModMetadata mod, Stream source, CancellationToken cancellationToken = default) =>
        SaveImageIntoAsync(GetModDirectory(mod), ModDirectoryNames.CardImageFileName, source, cancellationToken);

    /// <summary>
    /// Store the new card image for an edit of the mod, apart from its own card image until <see cref="ApplyEdit"/>.
    /// Only PNG and JPEG images are accepted.
    /// </summary>
    /// <exception cref="InvalidDataException">The stream is not a PNG or a JPEG image. Nothing is stored.</exception>
    public Task SaveEditCardImageAsync(ModMetadata mod, Stream source, CancellationToken cancellationToken = default) =>
        SaveImageIntoAsync(GetEditDirectory(mod), ModDirectoryNames.CardImageFileName, source, cancellationToken);

    /// <summary>
    /// Apply an edit to the mod's directory: the files and unused files stored for the edit replace or join the mod's, the removed ones go, the preview and the card
    ///  image are replaced or removed, and the directory takes the mod's new name.
    /// Nothing is deleted yet: what the edit replaces or removes is moved into a backup, so the edit can be undone with <see cref="RevertEdit"/> until
    ///  <see cref="FinishEdit"/>.
    /// When a step fails, the steps done so far are undone before the exception is thrown, and the same edit can be applied again.
    /// </summary>
    /// <param name="mod">The mod as it is before the edit.</param>
    /// <param name="newName">The mod's name after the edit.</param>
    /// <param name="uploadedPaths">The game paths of the files stored for the edit.</param>
    /// <param name="removedPaths">The game paths of the mod's files the edit removes.</param>
    /// <param name="uploadedUnusedPaths">The paths of the unused files stored for the edit.</param>
    /// <param name="removedUnusedPaths">The paths of the mod's unused files the edit removes.</param>
    /// <param name="previewChange">What the edit does with the preview.</param>
    /// <param name="cardImageChange">What the edit does with the card image.</param>
    /// <exception cref="IOException">A file or the directory could not be moved (in use, for example).</exception>
    /// <exception cref="UnauthorizedAccessException">A file or the directory could not be moved.</exception>
    public AppliedModEdit ApplyEdit(
        ModMetadata mod,
        string newName,
        IEnumerable<string> uploadedPaths,
        IEnumerable<string> removedPaths,
        IEnumerable<string> uploadedUnusedPaths,
        IEnumerable<string> removedUnusedPaths,
        ModPreviewChange previewChange,
        ModPreviewChange cardImageChange)
    {
        string modDirectory = GetModDirectory(mod);
        string renamedDirectory = Path.Combine(_libraryDirectory, _modDirectoryLayout.GetDirectoryName(mod.Id, newName));
        string editDirectory = GetEditDirectory(mod);
        string backupDirectory = GetBackupDirectory(editDirectory);
        List<(string Source, string Destination)> fileMoves = [];

        try
        {
            foreach (string removedPath in removedPaths)
                BackUp(_modDirectoryLayout.GetRelativeFilePath(removedPath));

            foreach (string removedUnusedPath in removedUnusedPaths)
                BackUp(_modDirectoryLayout.GetRelativeUnusedFilePath(removedUnusedPath));

            foreach (string uploadedPath in uploadedPaths)
                MoveIn(_modDirectoryLayout.GetRelativeFilePath(uploadedPath));

            foreach (string uploadedUnusedPath in uploadedUnusedPaths)
                MoveIn(_modDirectoryLayout.GetRelativeUnusedFilePath(uploadedUnusedPath));

            ChangeImage(ModDirectoryNames.PreviewFileName, previewChange);
            ChangeImage(ModDirectoryNames.CardImageFileName, cardImageChange);

            if (!string.Equals(modDirectory, renamedDirectory, StringComparison.Ordinal))
                RenameDirectory(modDirectory, renamedDirectory);
        }
        catch
        {
            MoveBack(fileMoves);

            throw;
        }

        return new AppliedModEdit(modDirectory, renamedDirectory, fileMoves);

        void BackUp(string relativePath)
        {
            string filePath = Path.Combine(modDirectory, relativePath);

            if (File.Exists(filePath))
                Move(filePath, Path.Combine(backupDirectory, relativePath));
        }

        // A file stored for the edit replaces or joins the mod's file at the same relative path.
        void MoveIn(string relativePath)
        {
            string storedPath = Path.Combine(editDirectory, relativePath);
            if (!File.Exists(storedPath))
                return;

            BackUp(relativePath);
            Move(storedPath, Path.Combine(modDirectory, relativePath));
        }

        void ChangeImage(string imageFileName, ModPreviewChange change)
        {
            string? storedImage = change == ModPreviewChange.Replace ? _modDirectoryLayout.FindImage(editDirectory, imageFileName) : null;
            if (change != ModPreviewChange.Remove && storedImage is null)
                return;

            string? existingImage = _modDirectoryLayout.FindImage(modDirectory, imageFileName);
            if (existingImage is not null)
                Move(existingImage, Path.Combine(backupDirectory, Path.GetFileName(existingImage)));

            if (storedImage is not null)
                Move(storedImage, Path.Combine(modDirectory, Path.GetFileName(storedImage)));
        }

        void Move(string sourcePath, string destinationPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Move(sourcePath, destinationPath);
            fileMoves.Add((sourcePath, destinationPath));
        }
    }

    /// <summary>
    /// Undo an edit that was applied: the directory takes its old name back, the files stored for the edit go back to it (so it can be applied again), and the mod's
    ///  own files back to where they were.
    /// </summary>
    /// <exception cref="IOException">A file or the directory could not be moved back (in use, for example).</exception>
    /// <exception cref="UnauthorizedAccessException">A file or the directory could not be moved back.</exception>
    public void RevertEdit(AppliedModEdit appliedEdit)
    {
        if (!string.Equals(appliedEdit.ModDirectory, appliedEdit.RenamedDirectory, StringComparison.Ordinal))
            RenameDirectory(appliedEdit.RenamedDirectory, appliedEdit.ModDirectory);

        MoveBack(appliedEdit.FileMoves);
    }

    /// <summary>
    /// Finish an edit that was applied, once the catalog matches it: the backup of what it replaced or removed is deleted with the rest of what was stored for it, and
    ///  so are the directories it left empty.
    /// </summary>
    /// <exception cref="IOException">Something could not be deleted (in use, for example).</exception>
    /// <exception cref="UnauthorizedAccessException">Something could not be deleted.</exception>
    public void FinishEdit(AppliedModEdit appliedEdit)
    {
        string modDirectory = appliedEdit.RenamedDirectory;
        if (!Directory.Exists(modDirectory))
            return;

        string editDirectory = Path.Combine(modDirectory, ModDirectoryNames.EditDirectoryName);
        if (Directory.Exists(editDirectory))
            Directory.Delete(editDirectory, recursive: true);

        DeleteEmptyDirectories(modDirectory);
    }

    /// <summary>
    /// Apply a change of a draft's details to what it received, the way <see cref="ApplyEdit"/> applies an edit: the files and unused files it no longer announces go,
    ///  a preview or card image it no longer announces is removed, and the directory takes the draft's new name.
    /// A draft that received nothing yet has no directory, and nothing changes.
    /// </summary>
    /// <exception cref="IOException">A file or the directory could not be moved (in use, for example).</exception>
    /// <exception cref="UnauthorizedAccessException">A file or the directory could not be moved.</exception>
    public AppliedModEdit ChangeDraft(ModMetadata draft, string newName, IEnumerable<string> removedPaths, IEnumerable<string> removedUnusedPaths, ModPreviewChange previewChange, ModPreviewChange cardImageChange)
    {
        string draftDirectory = GetModDirectory(draft);

        if (!Directory.Exists(draftDirectory))
            return new AppliedModEdit(draftDirectory, draftDirectory, []);

        return ApplyEdit(draft, newName, [], removedPaths, [], removedUnusedPaths, previewChange, cardImageChange);
    }

    /// <summary>
    /// Copy a mod's files and preview into the directory of <paramref name="copy"/>, which must not exist yet.
    /// An edit in progress (its <see cref="ModDirectoryNames.EditDirectoryName"/> directory) is not copied.
    /// When copying fails, what was copied so far is deleted.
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
    /// Whether a mod renamed to <paramref name="newName"/> would get a directory that something else already uses (a directory left over from an earlier mod, for example).
    /// </summary>
    public bool IsRenameBlocked(ModMetadata mod, string newName)
    {
        string modDirectory = GetModDirectory(mod);
        string renamedDirectory = Path.Combine(_libraryDirectory, _modDirectoryLayout.GetDirectoryName(mod.Id, newName));

        // Windows does not tell names apart by letter case, so a directory that only differs in case is the mod's own.
        return !string.Equals(modDirectory, renamedDirectory, StringComparison.OrdinalIgnoreCase) && Directory.Exists(renamedDirectory);
    }

    /// <summary>
    /// The stored file's path, or null when it is not in the library (a path that would leave the mod's directory is never in the library).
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

    /// <summary>
    /// The stored unused file's path, or null when it is not in the library (a path that would leave the directory is never in the library).
    /// </summary>
    public string? FindUnusedFile(ModMetadata mod, ModUnusedFile file)
    {
        try
        {
            string path = GetUnusedFilePath(mod, file.Path);

            return File.Exists(path) ? path : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    public string? FindPreview(ModMetadata mod) =>
        _modDirectoryLayout.FindPreview(GetModDirectory(mod));

    public string? FindCardImage(ModMetadata mod) =>
        _modDirectoryLayout.FindCardImage(GetModDirectory(mod));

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
    /// The stale directories: directories directly inside the library that none of the given mods point to (the mods of the catalog and the drafts) and that nothing
    ///  has written to for <see cref="StaleAfter"/>.
    /// A directory written to more recently may belong to an import that is still running (its directory exists before its catalog entry does), so it is left alone.
    /// This is the one place that says what is stale: what it returns is exactly what <see cref="DeleteStaleDirectory"/> is meant to delete.
    /// </summary>
    public IReadOnlyList<StaleDirectory> FindStaleDirectories(IEnumerable<ModMetadata> mods)
    {
        IEnumerable<string> modDirectoryQuery =
            from mod in mods
            select GetModDirectory(mod);

        HashSet<string> modDirectories = modDirectoryQuery.ToHashSet(StringComparer.OrdinalIgnoreCase);
        DateTime staleBefore = DateTime.UtcNow - StaleAfter;

        IEnumerable<StaleDirectory> query =
            from directory in Directory.EnumerateDirectories(_libraryDirectory)
            where !modDirectories.Contains(directory)
            where GetLastWriteTimeUtc(directory) < staleBefore
            select DescribeDirectory(directory);

        return query.ToList();
    }

    /// <summary>
    /// Delete a stale directory with everything in it.
    /// Only a directory directly inside the library is deleted.
    /// </summary>
    public void DeleteStaleDirectory(StaleDirectory staleDirectory)
    {
        string? parentDirectory = Path.GetDirectoryName(staleDirectory.FullPath);
        if (!string.Equals(parentDirectory, Path.TrimEndingDirectorySeparator(_libraryDirectory), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"'{staleDirectory.FullPath}' is not a directory directly inside the mod library.");

        Directory.Delete(staleDirectory.FullPath, recursive: true);
    }

    /// <summary>
    /// The size of every file in the library: the mods with their previews and edits, the drafts, and the stale directories.
    /// It reads the length of each file, so it takes longer the bigger the library is.
    /// </summary>
    /// <exception cref="IOException">A directory in the library could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">A directory in the library may not be read.</exception>
    public long MeasureLibraryBytes() =>
        new DirectoryInfo(_libraryDirectory).EnumerateFiles("*", SearchOption.AllDirectories).Sum(file => file.Length);

    /// <summary>
    /// The free and the total space on the disk that holds the library, or neither when that cannot be read (on Windows, a library on a network share).
    /// The library's own path is given, not its root: on Linux that finds the disk mounted where the library is, which need not be the one at "/".
    /// </summary>
    public DiskSpaceInfo MeasureDiskSpace()
    {
        try
        {
            DriveInfo drive = new DriveInfo(_libraryDirectory);

            return new DiskSpaceInfo { FreeBytes = drive.AvailableFreeSpace, TotalBytes = drive.TotalSize };
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return new DiskSpaceInfo();
        }
    }

    // The newest write to the directory itself or to anything inside it.
    private static DateTime GetLastWriteTimeUtc(string directory)
    {
        IEnumerable<DateTime> query =
            from entry in new DirectoryInfo(directory).EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            select entry.LastWriteTimeUtc;

        return query.Append(Directory.GetLastWriteTimeUtc(directory)).Max();
    }

    private static StaleDirectory DescribeDirectory(string directory)
    {
        FileInfo[] files = new DirectoryInfo(directory).GetFiles("*", SearchOption.AllDirectories);

        return new StaleDirectory(directory, files.Length, files.Sum(file => file.Length));
    }

    private string GetEditDirectory(ModMetadata mod) =>
        Path.Combine(GetModDirectory(mod), ModDirectoryNames.EditDirectoryName);

    // Copies the stream to the file while hashing it.
    // It is written under a name of its own first, so a transfer that breaks off never leaves part of a file where a whole one was stored (whose hash the database still has).
    private static async Task<(string Hash, long Length)> SaveFileToAsync(string destinationPath, Stream source, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        string partialPath = destinationPath + PartialFileExtension;
        long length = 0;

        try
        {
            await using (FileStream destination = File.Create(partialPath))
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

            File.Move(partialPath, destinationPath, overwrite: true);
        }
        catch
        {
            File.Delete(partialPath);

            throw;
        }

        return (Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(), length);
    }

    // Inside the edit's directory, under the one name none of the files stored there can have: a mod file's path never starts with the edit directory's name, an
    //  unused file's starts with the unused directory's, and the images have their own names.
    private static string GetBackupDirectory(string editDirectory) =>
        Path.Combine(editDirectory, ModDirectoryNames.EditDirectoryName);

    // The last move first, so a file that was backed up and then replaced is moved out of the way before it comes back.
    private static void MoveBack(IReadOnlyList<(string Source, string Destination)> fileMoves)
    {
        for (int index = fileMoves.Count - 1; index >= 0; index--)
        {
            (string sourcePath, string destinationPath) = fileMoves[index];
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.Move(destinationPath, sourcePath);
        }
    }

    // Removing a mod's files can leave the directories they were in empty; those go too.
    private static void DeleteEmptyDirectories(string modDirectory)
    {
        IEnumerable<string> query =
            from directory in Directory.EnumerateDirectories(modDirectory, "*", SearchOption.AllDirectories)
            orderby directory.Length descending
            select directory;

        foreach (string directory in query)
        {
            if (!Directory.EnumerateFileSystemEntries(directory).Any())
                Directory.Delete(directory);
        }
    }

    // A rename that only changes letter case goes through a temporary name, which Windows needs to see a change at all; when the second step fails, the directory gets
    //  its own name back.
    private static void RenameDirectory(string modDirectory, string renamedDirectory)
    {
        if (!string.Equals(modDirectory, renamedDirectory, StringComparison.OrdinalIgnoreCase))
        {
            Directory.Move(modDirectory, renamedDirectory);

            return;
        }

        string temporaryDirectory = modDirectory + RenameTemporarySuffix;
        Directory.Move(modDirectory, temporaryDirectory);

        try
        {
            Directory.Move(temporaryDirectory, renamedDirectory);
        }
        catch
        {
            Directory.Move(temporaryDirectory, modDirectory);

            throw;
        }
    }

    private async Task SaveImageIntoAsync(string directory, string imageFileName, Stream source, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);

        // Not named "preview.*" (or "card.*"), so that it is never taken for a stored image while it is being written; a name per image, as the preview and the card image
        //  may arrive at the same time.
        string temporaryPath = Path.Combine(directory, string.Format(UploadedImageTemporaryName, imageFileName));

        try
        {
            await using (FileStream destination = File.Create(temporaryPath))
                await source.CopyToAsync(destination, cancellationToken);

            if (DetectKnownExtension(temporaryPath) is null)
                throw new InvalidDataException($"The {imageFileName} image must be a PNG or a JPEG image.");

            CopyImageInto(directory, imageFileName, temporaryPath);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private void CopyImageInto(string directory, string imageFileName, string sourcePath)
    {
        Directory.CreateDirectory(directory);

        DeleteImage(directory, imageFileName);
        File.Copy(sourcePath, Path.Combine(directory, imageFileName + DetectExtension(sourcePath)), overwrite: true);
    }

    private void DeleteImage(string directory, string imageFileName)
    {
        string? existingImage = _modDirectoryLayout.FindImage(directory, imageFileName);

        if (existingImage is not null)
            File.Delete(existingImage);
    }

    // A path that would leave the mod's directory is refused (the layout throws InvalidDataException).
    private string GetFilePath(ModMetadata mod, string targetPath) =>
        Path.Combine(GetModDirectory(mod), _modDirectoryLayout.GetRelativeFilePath(targetPath));

    // A path that would leave the directory is refused here too.
    private string GetUnusedFilePath(ModMetadata mod, string path) =>
        Path.Combine(GetModDirectory(mod), _modDirectoryLayout.GetRelativeUnusedFilePath(path));

    // PNG and JPEG are recognised by their first bytes; anything else keeps the extension it had.
    private string DetectExtension(string imagePath)
    {
        string? knownExtension = DetectKnownExtension(imagePath);
        if (knownExtension is not null)
            return knownExtension;

        string ownExtension = Path.GetExtension(imagePath);

        return ownExtension.Length > 0 ? ownExtension.ToLowerInvariant() : _modDirectoryLayout.GetPreviewExtension(null);
    }

    // The extension of a PNG or JPEG image, told from its first bytes, or null for anything else.
    private string? DetectKnownExtension(string imagePath)
    {
        byte[] header = new byte[4];
        using FileStream stream = File.OpenRead(imagePath);
        int readCount = stream.Read(header, 0, header.Length);

        if (readCount == header.Length && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return _modDirectoryLayout.GetPreviewExtension("image/png");

        if (readCount >= 2 && header[0] == 0xFF && header[1] == 0xD8)
            return _modDirectoryLayout.GetPreviewExtension("image/jpeg");

        return null;
    }
}
