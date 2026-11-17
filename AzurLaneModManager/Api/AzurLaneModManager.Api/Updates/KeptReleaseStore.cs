using System.Text.Json;
using System.Text.Json.Serialization;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// The latest release GitHub gave (<see cref="KeptRelease"/>), kept in "latest-release.json" in <see cref="StorageLocations.UpdatesDirectory"/> so the Api still
///  offers it after a restart while GitHub cannot be reached.
/// </summary>
public sealed class KeptReleaseStore
{
    private const string FileName = "latest-release.json";
    private const string SavingFileName = FileName + ".saving";
    // The format of the file this version writes; a file of another format was written by another version, and is not read.
    private const int Format = 1;
    private const string FormatProperty = "format";
    private const int Sha256DigestLength = 64;

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _directory;
    private readonly string _path;
    private readonly string _savingPath;

    public KeptReleaseStore(StorageLocations storageLocations)
    {
        _directory = storageLocations.UpdatesDirectory;

        _path = Path.Combine(_directory, FileName);
        _savingPath = Path.Combine(_directory, SavingFileName);
    }

    /// <summary>
    /// The kept release; null when none is kept, or it was kept by a version that writes another format.
    /// </summary>
    /// <exception cref="JsonException">The file is not a kept release.</exception>
    /// <exception cref="IOException">The file could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file may not be read.</exception>
    public async Task<KeptRelease?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
            return null;

        await using FileStream stream = File.OpenRead(_path);
        using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(FormatProperty, out JsonElement format) || format.ValueKind != JsonValueKind.Number)
            throw new JsonException("The kept release has no format.");

        if (!format.TryGetInt32(out int formatNumber) || formatNumber != Format)
            return null;

        KeptReleaseFile kept = root.Deserialize<KeptReleaseFile>(JsonOptions) ?? throw new JsonException("The kept release is empty.");
        // A file edited by hand may give null for anything, which the parser writes into the members as it is.
        if (kept.Release is null || kept.Release.Tag is null || kept.Release.Name is null || kept.Release.Commit is null || kept.Release.PageUrl is null)
            throw new JsonException("The kept release has no complete release.");

        if (kept.Files is null || kept.Comparisons is null)
            throw new JsonException("The kept release has no files or no comparisons.");

        Dictionary<string, GitHubReleaseFile> files = new Dictionary<string, GitHubReleaseFile>(StringComparer.Ordinal);
        foreach ((string kind, KeptReleaseFileEntry? file) in kept.Files)
        {
            if (file is null || file.Name is null || file.DownloadAddress is null || file.Sha256 is null)
                throw new JsonException($"The kept release's file of kind '{kind}' is not complete.");
            // The digest names the downloaded file (ReleaseFileStorage), so it may hold nothing else.
            if (file.Sha256.Length != Sha256DigestLength || !file.Sha256.All(char.IsAsciiHexDigitLower))
                throw new JsonException($"The kept release's file of kind '{kind}' has no SHA-256 digest.");

            files[kind] = new GitHubReleaseFile(file.Name, file.Size, file.DownloadAddress, file.Sha256);
        }

        return new KeptRelease(kept.Release, files, kept.FoundAt, kept.Comparisons);
    }

    /// <summary>
    /// Keep <paramref name="release"/> in place of the release kept before.
    /// It is written next to the file first and then moved over it, so a save that stops halfway leaves the release kept before as it was.
    /// </summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file may not be written.</exception>
    public async Task SaveAsync(KeptRelease release, CancellationToken cancellationToken)
    {
        KeptReleaseFile kept = new KeptReleaseFile
        {
            Format = Format,
            FoundAt = release.FoundAt,
            Release = release.Info,
            Files = release.Files.ToDictionary(file => file.Key, file => (KeptReleaseFileEntry?)new KeptReleaseFileEntry(file.Value)),
            Comparisons = release.Comparisons.ToDictionary()
        };

        // The directory may have been deleted while the Api runs.
        Directory.CreateDirectory(_directory);
        await using (FileStream stream = new FileStream(_savingPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await JsonSerializer.SerializeAsync(stream, kept, JsonOptions, cancellationToken);
            stream.Flush(flushToDisk: true);
        }

        File.Move(_savingPath, _path, overwrite: true);
    }

    /// <summary>
    /// Keep no release any more; nothing happens when none is kept.
    /// </summary>
    /// <exception cref="IOException">The file could not be deleted, such as while it is open.</exception>
    /// <exception cref="UnauthorizedAccessException">The file may not be deleted.</exception>
    public void Delete() =>
        File.Delete(_path);

    // The file as it is written: its names stay the same in every version of this format.
    private sealed class KeptReleaseFile
    {
        public int Format { get; set; }

        public DateTimeOffset FoundAt { get; set; }

        public ReleaseInfo? Release { get; set; }

        public Dictionary<string, KeptReleaseFileEntry?>? Files { get; set; }

        public Dictionary<string, BuildFreshness>? Comparisons { get; set; }
    }

    private sealed class KeptReleaseFileEntry
    {
        public string? Name { get; set; }

        public long Size { get; set; }

        public Uri? DownloadAddress { get; set; }

        public string? Sha256 { get; set; }

        public KeptReleaseFileEntry()
        {
        }

        public KeptReleaseFileEntry(GitHubReleaseFile file)
        {
            Name = file.Name;
            Size = file.Size;
            DownloadAddress = file.DownloadAddress;
            Sha256 = file.Sha256;
        }
    }
}
