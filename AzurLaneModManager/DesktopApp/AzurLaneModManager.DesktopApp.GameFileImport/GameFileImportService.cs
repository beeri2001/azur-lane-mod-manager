using System.Globalization;
using System.Text.Json;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Events;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.DesktopApp.GameFileImport;

/// <summary>
/// The import from Android on the desktop: the game files the phone sent to the mod server wait there (the pending import), and this app downloads them into a
///  directory of its own, one per download, and imports that directory as it imports any other.
/// When the upload of a download's review ended, the files it holds are deleted from the mod server; a file the phone sent again meanwhile stays.
/// A cancelled review keeps them waiting (user, 2026-12-01).
/// The reference files the phone sends with them (the game's own layout files of modded paintings, for the previews) are downloaded into the download's References
///  directory, beside the AssetBundles directory that is imported, so they are never part of a mod (<see cref="FindReferenceDirectory"/>); they are no waiting files,
///  and are deleted from the mod server with the files.
/// While a download's review shows or uploads, its files are not offered to import again (<see cref="ImportableFiles"/>).
/// A downloaded copy is kept as long as a review shows it or a failed upload is uploaded again from it, and deleted after that (checked at start too, so a copy whose
///  review never ended goes then).
/// Publishes <see cref="WaitingGameFilesChanged"/> when what waits on the mod server was read again, and when a review starts or ends.
/// The downloads are made in the directory the constructor is given, one directory each; nothing else may be in it.
/// </summary>
public sealed class GameFileImportService
{
    private const string PartialFileSuffix = ".downloading";
    private const string ReferencesDirectoryName = "References";
    private const string DownloadDirectoryNameFormat = "yyyyMMdd-HHmmss";

    private readonly GameFileImportClient _client;
    private readonly FailedUploadService _failedUploadService;
    private readonly IProgressService _progressService;
    private readonly IEventBus _eventBus;
    private readonly string _downloadsDirectory;
    private readonly Lock _lock = new();
    // The downloads whose review may still show, by their directory, with the files and reference files as the mod server listed them.
    private readonly Dictionary<string, IReadOnlyList<GameFileImportFile>> _openDownloads = new Dictionary<string, IReadOnlyList<GameFileImportFile>>(StringComparer.OrdinalIgnoreCase);
    // The downloads still being written, by their directory, which no cleanup may delete under them.
    private readonly HashSet<string> _downloadingDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    // The files and reference files on the mod server, as they were read last.
    private volatile IReadOnlyList<GameFileImportFile> _listedFiles = [];

    /// <summary>
    /// The files waiting on the mod server, as they were read last, without the reference files; empty before the first read.
    /// </summary>
    public IReadOnlyList<GameFileImportFile> WaitingFiles
    {
        get
        {
            IEnumerable<GameFileImportFile> waitingQuery =
                from file in _listedFiles
                where !file.IsReference
                select file;

            return waitingQuery.ToList();
        }
    }

    /// <summary>
    /// The <see cref="WaitingFiles"/> that are in no review or its upload, which can be imported now; a file the phone sent while a review showed is among them.
    /// </summary>
    public IReadOnlyList<GameFileImportFile> ImportableFiles
    {
        get
        {
            IEnumerable<GameFileImportFile> importableQuery =
                from file in TakeableFiles
                where !file.IsReference
                select file;

            return importableQuery.ToList();
        }
    }

    // The files and reference files on the mod server that are in no review or its upload.
    private IReadOnlyList<GameFileImportFile> TakeableFiles
    {
        get
        {
            IReadOnlyList<GameFileImportFile> listedFiles = _listedFiles;
            HashSet<HeldFileKey> heldFiles;
            lock (_lock)
            {
                IEnumerable<HeldFileKey> heldQuery =
                    from download in _openDownloads.Values
                    from held in download
                    select GetHeldFileKey(held);

                heldFiles = heldQuery.ToHashSet();
            }

            IEnumerable<GameFileImportFile> takeableQuery =
                from file in listedFiles
                where !heldFiles.Contains(GetHeldFileKey(file))
                select file;

            return takeableQuery.ToList();
        }
    }

    public GameFileImportService(GameFileImportClient client, FailedUploadService failedUploadService, IProgressService progressService, IEventBus eventBus, string downloadsDirectory)
    {
        _client = client;
        _failedUploadService = failedUploadService;
        _progressService = progressService;
        _eventBus = eventBus;
        _downloadsDirectory = Path.GetFullPath(downloadsDirectory);
    }

    /// <summary>
    /// Read which files wait on <paramref name="api"/>; returns them without the reference files (<see cref="WaitingFiles"/>).
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time.</exception>
    /// <exception cref="JsonException">The answer was not a list of files.</exception>
    public async Task<IReadOnlyList<GameFileImportFile>> RefreshAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        _listedFiles = await _client.GetFilesAsync(api, cancellationToken);
        _eventBus.Publish(new WaitingGameFilesChanged());

        return WaitingFiles;
    }

    /// <summary>
    /// Download every file waiting on <paramref name="api"/> into a new directory, at their game paths, and the reference files into its References directory, one
    ///  progress step per file.
    /// Returns the directory to import: the AssetBundles directory in it, where the phone's files are, and nothing else.
    /// A download that fails deletes what it wrote.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused a request, or a file went away meanwhile.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the download was cancelled.</exception>
    /// <exception cref="JsonException">The list of files was not one.</exception>
    /// <exception cref="IOException">A file could not be written.</exception>
    /// <exception cref="InvalidDataException">A file's path would leave the directory.</exception>
    public async Task<string> DownloadAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        await RefreshAsync(api, cancellationToken);
        IReadOnlyList<GameFileImportFile> files = TakeableFiles;
        string directory;
        lock (_lock)
        {
            directory = CreateDownloadDirectory();
            _downloadingDirectories.Add(directory);
        }

        string assetBundlesDirectory = Path.Combine(directory, AzurLaneFileConstants.AssetBundlesDirectory);

        try
        {
            using ProgressOperation operation = _progressService.StartOperation(GameFileImportProgressKind.Download);
            IEnumerable<ProgressStep> stepQuery =
                from file in files
                select operation.AddStep(filePath: file.TargetPath);

            List<ProgressStep> steps = stepQuery.ToList();

            foreach ((GameFileImportFile file, ProgressStep step) in files.Zip(steps))
            {
                step.Start();
                await DownloadFileAsync(api, file.IsReference ? Path.Combine(directory, ReferencesDirectoryName) : directory, file, cancellationToken);
                step.Finish();
            }
        }
        catch
        {
            try
            {
                Directory.Delete(directory, recursive: true);
            }
            finally
            {
                lock (_lock)
                    _downloadingDirectories.Remove(directory);
            }

            throw;
        }

        lock (_lock)
        {
            _downloadingDirectories.Remove(directory);
            _openDownloads[directory] = files;
        }

        _eventBus.Publish(new WaitingGameFilesChanged());

        // A download of reference files alone still gives an AssetBundles directory, so the references are never imported.
        Directory.CreateDirectory(assetBundlesDirectory);

        return assetBundlesDirectory;
    }

    /// <summary>
    /// The directory of the reference files downloaded with the download that holds <paramref name="importedPath"/>, while its review may show: the game files' root
    ///  of the reference files, with their AssetBundles directory.
    /// Null when no download of this service holds the path, or it has no reference files.
    /// </summary>
    public string? FindReferenceDirectory(string importedPath)
    {
        string fullPath = Path.GetFullPath(importedPath);
        string? directory;
        lock (_lock)
            directory = _openDownloads.Keys.FirstOrDefault(candidate => IsInside(fullPath, candidate));

        if (directory is null)
            return null;

        string referenceDirectory = Path.Combine(directory, ReferencesDirectoryName);

        return Directory.Exists(referenceDirectory) ? referenceDirectory : null;
    }

    /// <summary>
    /// The upload of the review of <paramref name="importedPath"/> ended.
    /// When that is a download of this service, its files are deleted from the mod server (<paramref name="api"/>, when one is known) and the copies no longer needed
    ///  are deleted; any other path is not this service's and nothing happens.
    /// A mod server that cannot be reached keeps the files; the user can import them again or discard them.
    /// </summary>
    public async Task EndReviewAsync(DiscoveredApi? api, string importedPath)
    {
        IReadOnlyList<GameFileImportFile>? files = TakeOpenDownload(Path.GetFullPath(importedPath));
        if (files is null)
            return;

        if (api is not null)
        {
            try
            {
                await _client.DeleteFilesAsync(api, files, CancellationToken.None);
                await RefreshAsync(api, CancellationToken.None);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ModServerRefusedException or JsonException)
            {
                // The files stay waiting on the mod server.
            }
        }

        await DeleteUnusedCopiesAsync();
    }

    /// <summary>
    /// The review of <paramref name="importedPath"/> was cancelled.
    /// When that is a download of this service, its files stay waiting on the mod server to be imported later (user, 2026-12-01), and the copies no longer needed are
    ///  deleted; any other path is not this service's and nothing happens.
    /// </summary>
    public async Task CancelReviewAsync(string importedPath)
    {
        if (TakeOpenDownload(Path.GetFullPath(importedPath)) is null)
            return;

        await DeleteUnusedCopiesAsync();
    }

    /// <summary>
    /// Delete every file waiting on <paramref name="api"/> that is in no review or its upload (<see cref="ImportableFiles"/>), and the reference files with them,
    ///  without importing them.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request, or could not delete a file.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time.</exception>
    /// <exception cref="JsonException">The list of files was not one.</exception>
    public async Task DiscardAsync(DiscoveredApi api)
    {
        await RefreshAsync(api, CancellationToken.None);
        await _client.DeleteFilesAsync(api, TakeableFiles, CancellationToken.None);
        await RefreshAsync(api, CancellationToken.None);
    }

    /// <summary>
    /// Delete the downloaded copies no review shows and no failed upload is uploaded again from.
    /// A copy that cannot be deleted now (a file in use) is tried again the next time.
    /// </summary>
    public async Task DeleteUnusedCopiesAsync()
    {
        if (!Directory.Exists(_downloadsDirectory))
            return;

        IReadOnlyList<FailedUpload> failedUploads = await _failedUploadService.GetFailedUploadsAsync();
        IEnumerable<string> sourceQuery =
            from failedUpload in failedUploads
            from file in failedUpload.ProposedMod.Files
            select Path.GetFullPath(file.SourcePath);

        List<string> sourcePaths = sourceQuery.ToList();

        foreach (string directory in Directory.GetDirectories(_downloadsDirectory))
        {
            if (IsOpen(directory) || sourcePaths.Any(sourcePath => IsInside(sourcePath, directory)))
                continue;

            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Tried again the next time.
            }
        }
    }

    // Written under a name of its own first, so a download that breaks off never leaves part of a file that looks whole.
    private async Task DownloadFileAsync(DiscoveredApi api, string directory, GameFileImportFile file, CancellationToken cancellationToken)
    {
        string path = Path.GetFullPath(Path.Combine([directory, .. file.TargetPath.Split('/')]));
        if (!IsInside(path, directory))
            throw new InvalidDataException($"'{file.TargetPath}' would leave the download's directory.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string partialPath = path + PartialFileSuffix;

        await using (FileStream destination = File.Create(partialPath))
            await _client.DownloadFileAsync(api, file, destination, cancellationToken);

        File.Move(partialPath, path, overwrite: true);
    }

    // Named after the time, and made unique when two downloads start within the same second.
    private string CreateDownloadDirectory()
    {
        string name = DateTime.Now.ToString(DownloadDirectoryNameFormat, CultureInfo.InvariantCulture);
        string directory = Path.Combine(_downloadsDirectory, name);

        for (int number = 2; Directory.Exists(directory); number++)
            directory = Path.Combine(_downloadsDirectory, $"{name}-{number}");

        Directory.CreateDirectory(directory);

        return directory;
    }

    // Ends the review of the download that holds importedPath, so its files can be imported again (or are deleted next); null when no download holds it.
    private IReadOnlyList<GameFileImportFile>? TakeOpenDownload(string importedPath)
    {
        IReadOnlyList<GameFileImportFile>? files;
        lock (_lock)
        {
            string? directory = _openDownloads.Keys.FirstOrDefault(candidate => IsInside(importedPath, candidate));
            if (directory is null || !_openDownloads.Remove(directory, out files))
                return null;
        }

        _eventBus.Publish(new WaitingGameFilesChanged());

        return files;
    }

    // A download whose review may still show holds a file as the mod server listed it: the same path, size and time it was received, so a file the phone sent again
    //  since is not held.
    private static HeldFileKey GetHeldFileKey(GameFileImportFile file) =>
        new HeldFileKey(file.TargetPath, file.IsReference, file.Length, file.ReceivedAt);

    // A download still being written, or one whose review may still show.
    private bool IsOpen(string directory)
    {
        string fullPath = Path.GetFullPath(directory);
        lock (_lock)
            return _downloadingDirectories.Contains(fullPath) || _openDownloads.ContainsKey(fullPath);
    }

    private static bool IsInside(string path, string directory) =>
        path.Equals(directory, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(directory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    // What tells a file the mod server listed from one it lists later (GetHeldFileKey); equal by value.
    private readonly record struct HeldFileKey
    {
        public string TargetPath { get; }

        public bool IsReference { get; }

        public long Length { get; }

        public DateTimeOffset ReceivedAt { get; }

        public HeldFileKey(string targetPath, bool isReference, long length, DateTimeOffset receivedAt)
        {
            TargetPath = targetPath;
            IsReference = isReference;
            Length = length;
            ReceivedAt = receivedAt;
        }
    }
}
