using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// The files of the latest release the Api offers the apps (<see cref="OfferFiles"/>), downloaded from GitHub into <see cref="ReleaseFileStorage"/>, one download at a
///  time per file.
/// Only the latest release's files are kept: the files of an older release are deleted as soon as a newer release is offered, and a file that cannot be deleted yet
///  (an app may still be downloading it) is tried again after the next download or offer.
/// </summary>
public sealed class ReleaseFileService
{
    private readonly ReleaseFileStorage _storage;
    private readonly ReleaseFileDownloader _downloader;
    private readonly ILogger<ReleaseFileService> _logger;
    private readonly Lock _lock = new Lock();
    private Dictionary<string, OfferedFile> _offeredFiles = [];

    public ReleaseFileService(ReleaseFileStorage storage, ReleaseFileDownloader downloader, ILogger<ReleaseFileService> logger)
    {
        _storage = storage;
        _downloader = downloader;
        _logger = logger;
    }

    /// <summary>
    /// Offers the files of the latest release, by their kind, in place of the files offered before; no files when there is no release.
    /// A file offered before stays as it is, except that a download that failed counts as not downloaded again.
    /// A file downloaded before the Api started is ready at once when its digest still matches.
    /// </summary>
    public void OfferFiles(IReadOnlyDictionary<string, GitHubReleaseFile> files)
    {
        // Before the lock: checking a kept file reads all of it.
        HashSet<string> keptDigests = [];
        foreach ((string kind, GitHubReleaseFile file) in files)
        {
            if (!IsOffered(kind, file) && _storage.Has(file))
                keptDigests.Add(file.Sha256);
        }

        lock (_lock)
        {
            Dictionary<string, OfferedFile> offeredFiles = [];
            foreach ((string kind, GitHubReleaseFile file) in files)
                offeredFiles[kind] = KeepOrReplace(_offeredFiles.GetValueOrDefault(kind), file, keptDigests);

            foreach ((string kind, OfferedFile offered) in _offeredFiles)
            {
                if (!offeredFiles.TryGetValue(kind, out OfferedFile? kept) || kept != offered)
                    offered.Cancellation.Cancel();
            }

            _offeredFiles = offeredFiles;
        }

        DeleteFilesNotOffered();
    }

    /// <summary>
    /// The offered files by their kind, with whether each is ready.
    /// </summary>
    public IReadOnlyDictionary<string, ReleaseFileStatus> GetStatuses()
    {
        lock (_lock)
        {
            Dictionary<string, ReleaseFileStatus> statuses = [];
            foreach ((string kind, OfferedFile offered) in _offeredFiles)
                statuses[kind] = new ReleaseFileStatus { State = offered.State, Size = offered.File.Size, Sha256 = offered.File.Sha256 };

            return statuses;
        }
    }

    /// <summary>
    /// The offered file of <paramref name="kind"/>, when it is downloaded and checked; null otherwise.
    /// </summary>
    public ReadyReleaseFile? FindReadyFile(string kind)
    {
        lock (_lock)
        {
            if (!_offeredFiles.TryGetValue(kind, out OfferedFile? offered) || offered.State != ReleaseFileState.Ready)
                return null;

            string path = _storage.GetPath(offered.File.Sha256);
            if (!File.Exists(path))
            {
                // Deleted by someone else: it is downloaded again when it is asked for.
                offered.State = ReleaseFileState.NotDownloaded;
                return null;
            }

            return new ReadyReleaseFile(path, offered.File);
        }
    }

    /// <summary>
    /// Starts downloading every offered file that has not been downloaded yet; a file whose download failed waits until it is asked for, or offered again.
    /// </summary>
    public void StartMissingDownloads()
    {
        lock (_lock)
        {
            foreach (OfferedFile offered in _offeredFiles.Values)
            {
                if (offered.State == ReleaseFileState.NotDownloaded)
                    Start(offered);
            }
        }
    }

    /// <summary>
    /// Starts downloading the offered file of <paramref name="kind"/>, also when its last download failed, unless it is ready or downloading already.
    /// </summary>
    public void StartDownload(string kind)
    {
        lock (_lock)
        {
            if (_offeredFiles.TryGetValue(kind, out OfferedFile? offered))
                Start(offered);
        }
    }

    /// <summary>
    /// Downloads the offered file of <paramref name="kind"/> as <see cref="StartDownload"/> does, and waits until it is ready, its download failed, or it is no longer
    ///  offered.
    /// </summary>
    public Task DownloadAsync(string kind)
    {
        lock (_lock)
        {
            if (!_offeredFiles.TryGetValue(kind, out OfferedFile? offered))
                return Task.CompletedTask;

            return Start(offered);
        }
    }

    private bool IsOffered(string kind, GitHubReleaseFile file)
    {
        lock (_lock)
            return _offeredFiles.TryGetValue(kind, out OfferedFile? offered) && IsSameFile(offered, file);
    }

    // keptDigests: the files that were checked on disk, because they were not offered yet.
    private static OfferedFile KeepOrReplace(OfferedFile? offered, GitHubReleaseFile file, IReadOnlySet<string> keptDigests)
    {
        if (offered is not null && IsSameFile(offered, file))
        {
            if (offered.State == ReleaseFileState.DownloadFailed)
                offered.State = ReleaseFileState.NotDownloaded;

            return offered;
        }

        return new OfferedFile(file, keptDigests.Contains(file.Sha256) ? ReleaseFileState.Ready : ReleaseFileState.NotDownloaded);
    }

    private static bool IsSameFile(OfferedFile offered, GitHubReleaseFile file) =>
        offered.File.Sha256 == file.Sha256 && offered.File.Size == file.Size;

    private Task Start(OfferedFile offered)
    {
        if (offered.State == ReleaseFileState.Ready)
            return Task.CompletedTask;
        if (offered.State == ReleaseFileState.Downloading && offered.Download is Task download)
            return download;

        offered.State = ReleaseFileState.Downloading;
        offered.Download = Task.Run(() => DownloadInBackgroundAsync(offered));
        return offered.Download;
    }

    // Nobody may wait for a download, so it never throws: what went wrong is logged, and the file's state says it failed.
    private async Task DownloadInBackgroundAsync(OfferedFile offered)
    {
        bool downloaded = false;
        try
        {
            _storage.CreateDirectory();
            downloaded = await _downloader.DownloadAsync(offered.File, _storage.GetDownloadingPath(offered.File.Sha256), _storage.GetPath(offered.File.Sha256), offered.Cancellation.Token);
        }
        catch (OperationCanceledException) when (offered.Cancellation.IsCancellationRequested)
        {
            // A newer release replaced this file, or it was withdrawn.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "{Name} of the latest release could not be downloaded.", offered.File.Name);
        }

        lock (_lock)
            offered.State = downloaded ? ReleaseFileState.Ready : ReleaseFileState.DownloadFailed;

        // A file whose download ended after it was no longer offered is deleted here, with any file a previous clean-up could not delete.
        DeleteFilesNotOffered();
    }

    // Under the lock, so no file becomes ready and no download starts between deciding what to keep and deleting the rest.
    // A clean-up that fails changes nothing: it is tried again after the next download or offer.
    private void DeleteFilesNotOffered()
    {
        lock (_lock)
        {
            HashSet<string> readyDigests = [];
            HashSet<string> downloadingDigests = [];
            foreach (OfferedFile offered in _offeredFiles.Values)
            {
                if (offered.State == ReleaseFileState.Ready)
                    readyDigests.Add(offered.File.Sha256);
                else if (offered.State == ReleaseFileState.Downloading)
                    downloadingDigests.Add(offered.File.Sha256);
            }

            try
            {
                foreach (string path in _storage.DeleteAllBut(readyDigests, downloadingDigests))
                    _logger.LogInformation("{Path}, a file of an older release, could not be deleted yet; it is tried again later.", path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "The files of older releases could not be deleted.");
            }
        }
    }

    // A file of the latest release, and what the Api did with it.
    private sealed class OfferedFile
    {
        public GitHubReleaseFile File { get; }

        public ReleaseFileState State { get; set; }

        public Task? Download { get; set; }

        /// <summary>
        /// Cancelled when the file is no longer offered.
        /// </summary>
        public CancellationTokenSource Cancellation { get; } = new CancellationTokenSource();

        public OfferedFile(GitHubReleaseFile file, ReleaseFileState state)
        {
            File = file;
            State = state;
        }
    }
}
