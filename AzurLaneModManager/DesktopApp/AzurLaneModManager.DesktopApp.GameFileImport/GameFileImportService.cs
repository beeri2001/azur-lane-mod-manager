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
/// When the review of a download ends (cancelled, or its upload ended), the files it holds are deleted from the mod server; a file the phone sent again meanwhile stays.
/// A downloaded copy is kept as long as a review shows it or a failed upload is uploaded again from it, and deleted after that (checked at start too, so a copy whose
///  review never ended goes then).
/// Publishes <see cref="WaitingGameFilesChanged"/> when what waits on the mod server was read again.
/// The downloads are made in the directory the constructor is given, one directory each; nothing else may be in it.
/// </summary>
public sealed class GameFileImportService
{
    private const string PartialFileSuffix = ".downloading";
    private const string DownloadDirectoryNameFormat = "yyyyMMdd-HHmmss";

    private readonly GameFileImportClient _client;
    private readonly FailedUploadService _failedUploadService;
    private readonly IProgressService _progressService;
    private readonly IEventBus _eventBus;
    private readonly string _downloadsDirectory;
    private readonly Lock _lock = new();
    // The downloads whose review may still show, by their directory, with the files as the mod server listed them.
    private readonly Dictionary<string, IReadOnlyList<GameFileImportFile>> _openDownloads = new Dictionary<string, IReadOnlyList<GameFileImportFile>>(StringComparer.OrdinalIgnoreCase);
    private volatile IReadOnlyList<GameFileImportFile> _waitingFiles = [];

    /// <summary>
    /// The files waiting on the mod server, as they were read last; empty before the first read.
    /// </summary>
    public IReadOnlyList<GameFileImportFile> WaitingFiles => _waitingFiles;

    public GameFileImportService(GameFileImportClient client, FailedUploadService failedUploadService, IProgressService progressService, IEventBus eventBus, string downloadsDirectory)
    {
        _client = client;
        _failedUploadService = failedUploadService;
        _progressService = progressService;
        _eventBus = eventBus;
        _downloadsDirectory = Path.GetFullPath(downloadsDirectory);
    }

    /// <summary>
    /// Read which files wait on <paramref name="api"/>.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time.</exception>
    /// <exception cref="JsonException">The answer was not a list of files.</exception>
    public async Task<IReadOnlyList<GameFileImportFile>> RefreshAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        IReadOnlyList<GameFileImportFile> files = await _client.GetFilesAsync(api, cancellationToken);
        _waitingFiles = files;
        _eventBus.Publish(new WaitingGameFilesChanged());

        return files;
    }

    /// <summary>
    /// Download every file waiting on <paramref name="api"/> into a new directory, at their game paths, one progress step per file.
    /// Returns the directory to import: the AssetBundles directory in it, where the phone's files are.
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
        IReadOnlyList<GameFileImportFile> files = await RefreshAsync(api, cancellationToken);
        string directory = CreateDownloadDirectory();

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
                await DownloadFileAsync(api, directory, file.TargetPath, cancellationToken);
                step.Finish();
            }
        }
        catch
        {
            Directory.Delete(directory, recursive: true);

            throw;
        }

        lock (_lock)
            _openDownloads[directory] = files;

        string assetBundlesDirectory = Path.Combine(directory, AzurLaneFileConstants.AssetBundlesDirectory);

        return Directory.Exists(assetBundlesDirectory) ? assetBundlesDirectory : directory;
    }

    /// <summary>
    /// The review of <paramref name="importedPath"/> ended: it was cancelled, or its upload ended.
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
    /// Delete every file waiting on <paramref name="api"/>, without importing them.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request, or could not delete a file.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time.</exception>
    /// <exception cref="JsonException">The list of files was not one.</exception>
    public async Task DiscardAsync(DiscoveredApi api)
    {
        IReadOnlyList<GameFileImportFile> files = await _client.GetFilesAsync(api, CancellationToken.None);
        await _client.DeleteFilesAsync(api, files, CancellationToken.None);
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
    private async Task DownloadFileAsync(DiscoveredApi api, string directory, string targetPath, CancellationToken cancellationToken)
    {
        string path = Path.GetFullPath(Path.Combine([directory, .. targetPath.Split('/')]));
        if (!IsInside(path, directory))
            throw new InvalidDataException($"'{targetPath}' would leave the download's directory.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string partialPath = path + PartialFileSuffix;

        await using (FileStream destination = File.Create(partialPath))
            await _client.DownloadFileAsync(api, targetPath, destination, cancellationToken);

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

    private IReadOnlyList<GameFileImportFile>? TakeOpenDownload(string importedPath)
    {
        lock (_lock)
        {
            string? directory = _openDownloads.Keys.FirstOrDefault(candidate => IsInside(importedPath, candidate));
            if (directory is null || !_openDownloads.Remove(directory, out IReadOnlyList<GameFileImportFile>? files))
                return null;

            return files;
        }
    }

    private bool IsOpen(string directory)
    {
        lock (_lock)
            return _openDownloads.ContainsKey(Path.GetFullPath(directory));
    }

    private static bool IsInside(string path, string directory) =>
        path.Equals(directory, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(directory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
