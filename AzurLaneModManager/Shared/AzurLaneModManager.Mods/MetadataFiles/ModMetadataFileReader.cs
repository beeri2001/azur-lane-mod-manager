using System.Security.Cryptography;
using System.Text.Json;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// Reads a mod's metadata file (<see cref="ModMetadataFile"/>) and checks it against the directory it lies in: a known
/// format version, a placement within its limits, game paths that are game paths, each listed once, each file there with
/// the size and the hash the file says, and the named preview there. The details themselves are checked by the import
/// review, as any proposed mod's are.
/// </summary>
public sealed class ModMetadataFileReader
{
    private const int HashBufferSize = 81920;
    private const string VersionPropertyName = "formatVersion";

    private readonly ModDirectoryLayout _modDirectoryLayout;

    public ModMetadataFileReader(ModDirectoryLayout modDirectoryLayout)
    {
        _modDirectoryLayout = modDirectoryLayout;
    }

    /// <summary>
    /// Whether <paramref name="directory"/> holds a metadata file, that is, whether it is a mod in the suite's own format.
    /// </summary>
    public bool HasMetadataFile(string directory) =>
        File.Exists(Path.Combine(directory, ModMetadataFile.FileName));

    /// <summary>
    /// Read the metadata file in <paramref name="modDirectory"/> and check the directory against it. Each game file is
    /// read in full for its hash. The file comes back with its game paths as the catalog writes them, its hashes in
    /// lowercase, and no null in its lists.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ModMetadataFileReading Read(string modDirectory, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ModMetadataFile? file;
        try
        {
            file = ReadFile(Path.Combine(modDirectory, ModMetadataFile.FileName));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new ModMetadataFileReading(null, [new ModMetadataFileIssue(ModMetadataFileProblem.Unreadable, null)]);
        }

        if (file is null)
            return new ModMetadataFileReading(null, [new ModMetadataFileIssue(ModMetadataFileProblem.VersionUnknown, null)]);

        List<ModMetadataFileIssue> issues = [];
        if (!file.PreviewPlacement.IsWithinLimits())
            issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.PlacementOutOfLimits, null));

        CheckFiles(modDirectory, file, issues, cancellationToken);
        CheckUnusedFiles(file, issues);
        CheckPreview(modDirectory, file, issues);

        return new ModMetadataFileReading(file, issues);
    }

    // The version is read first: a file of another version may have other fields, which would not be read right. Null for
    // a version this build does not know.
    private static ModMetadataFile? ReadFile(string path)
    {
        using FileStream stream = File.OpenRead(path);
        using JsonDocument document = JsonDocument.Parse(stream);

        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty(VersionPropertyName, out JsonElement version)
            || version.ValueKind != JsonValueKind.Number
            || !version.TryGetInt32(out int formatVersion))
            throw new JsonException("The file has no format version.");

        if (formatVersion != ModMetadataFile.CurrentFormatVersion)
            return null;

        ModMetadataFile file = document.RootElement.Deserialize<ModMetadataFile>(ModMetadataFile.JsonOptions)
            ?? throw new JsonException("The file is empty.");

        // A null in the file where a list or a text belongs is read as empty, so nothing after this meets a null. A ship
        // listed twice is the mod's ship once.
        file.Name ??= string.Empty;
        file.Description ??= string.Empty;
        file.Category ??= string.Empty;
        file.Authors ??= [];
        file.Tags ??= [];
        file.Files ??= [];
        file.UnusedFiles ??= [];
        file.PreviewPlacement ??= new ModPreviewPlacement();
        file.Authors.RemoveAll(author => author is null);
        file.Tags.RemoveAll(tag => tag is null);
        file.ShipIds = file.ShipIds?.Distinct().ToList() ?? [];

        return file;
    }

    // Each game path is given back as the catalog writes it ("AssetBundles/live2d/x"), and each hash in lowercase, so a
    // path written another way ("live2d\x") is the same file, and is found when it is listed twice.
    private void CheckFiles(string modDirectory, ModMetadataFile file, List<ModMetadataFileIssue> issues, CancellationToken cancellationToken)
    {
        if (file.Files.Count == 0)
        {
            issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.NoFiles, null));
            return;
        }

        HashSet<string> seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ModMetadataFileEntry? entry in file.Files)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.TargetPath))
            {
                issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.PathInvalid, null));
                continue;
            }

            string relativePath;
            try
            {
                relativePath = _modDirectoryLayout.GetRelativeFilePath(entry.TargetPath);
            }
            catch (InvalidDataException)
            {
                issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.PathInvalid, entry.TargetPath));
                continue;
            }

            entry.TargetPath = $"{AzurLaneFileConstants.AssetBundlesDirectory}/{relativePath}";
            entry.ContentHash = entry.ContentHash?.ToLowerInvariant() ?? string.Empty;
            if (!seenPaths.Add(relativePath))
            {
                issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.PathListedTwice, entry.TargetPath));
                continue;
            }

            ModMetadataFileProblem? problem = CheckFile(modDirectory, relativePath, entry, cancellationToken);
            if (problem is ModMetadataFileProblem fileProblem)
                issues.Add(new ModMetadataFileIssue(fileProblem, entry.TargetPath));
        }
    }

    // What is wrong with one listed file, at its place in the directory, or null when it is there as the metadata file
    // says.
    private static ModMetadataFileProblem? CheckFile(string modDirectory, string relativePath, ModMetadataFileEntry entry, CancellationToken cancellationToken)
    {
        FileInfo fileInfo;
        try
        {
            fileInfo = new FileInfo(Path.Combine(modDirectory, relativePath));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return ModMetadataFileProblem.PathInvalid;
        }

        if (!fileInfo.Exists)
            return ModMetadataFileProblem.FileMissing;

        if (fileInfo.Length != entry.ContentLength)
            return ModMetadataFileProblem.FileSizeWrong;

        try
        {
            string hash = Hash(fileInfo.FullName, cancellationToken);
            return hash == entry.ContentHash ? null : ModMetadataFileProblem.FileHashWrong;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return ModMetadataFileProblem.FileUnreadable;
        }
    }

    // Only the paths: an unused file is never installed, so one missing or changed since the export is taken as the
    // directory has it. Each path is given back with "/" between its directories, and each hash in lowercase.
    private void CheckUnusedFiles(ModMetadataFile file, List<ModMetadataFileIssue> issues)
    {
        HashSet<string> seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ModMetadataFileUnusedEntry? entry in file.UnusedFiles)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Path))
            {
                issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.UnusedPathInvalid, null));
                continue;
            }

            string path;
            try
            {
                path = _modDirectoryLayout.NormalizeUnusedFilePath(entry.Path);
            }
            catch (InvalidDataException)
            {
                issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.UnusedPathInvalid, entry.Path));
                continue;
            }

            entry.Path = path;
            entry.ContentHash = entry.ContentHash?.ToLowerInvariant() ?? string.Empty;
            if (!seenPaths.Add(path))
                issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.UnusedPathListedTwice, path));
        }
    }

    // The preview is a file right in the mod's directory, named as the file says.
    private static void CheckPreview(string modDirectory, ModMetadataFile file, List<ModMetadataFileIssue> issues)
    {
        string? preview = file.Preview;
        if (preview is null)
            return;

        if (preview.Length == 0 || preview != Path.GetFileName(preview) || preview is "." or "..")
        {
            issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.PreviewNameInvalid, preview));
            return;
        }

        if (!File.Exists(Path.Combine(modDirectory, preview)))
            issues.Add(new ModMetadataFileIssue(ModMetadataFileProblem.PreviewMissing, preview));
    }

    // Read in pieces, so a cancellation stops it between them.
    private static string Hash(string path, CancellationToken cancellationToken)
    {
        using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, HashBufferSize);
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[HashBufferSize];
        int count;
        while ((count = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            hash.AppendData(buffer, 0, count);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}
