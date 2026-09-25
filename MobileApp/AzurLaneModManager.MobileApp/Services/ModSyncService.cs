using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using AzurLaneModManager.Core;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Core.Requests;
using AzurLaneModManager.Data;

namespace AzurLaneModManager.MobileApp.Services;

public enum ModSyncState
{
    NotStarted,
    Syncing,
    Synced,
    Failed
}

/// <summary>
/// Copies the Api's library to the phone: the mods' metadata into the local database, and the preview images and mod
/// files into the app's own storage, so the library can be shown and applied without the Api. One-directional for
/// now (Api to phone).
/// </summary>
public sealed class ModSyncService
{
    private const int DownloadParallelism = 4;
    private const int CopyBufferSize = 81920;

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(60);
    private static readonly JsonSerializerOptions JsonOptions = ApiJson.CreateOptions();

    private readonly ApiDiscoveryService _apiDiscoveryService;
    private readonly ModCatalogStore _modCatalogStore;
    private readonly HttpClient _httpClient = new() { Timeout = RequestTimeout };
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private readonly object _stateLock = new();
    // Changed under the lock, read without it: each is a single value.
    private volatile ModSyncState _state = ModSyncState.NotStarted;
    private volatile string _message = string.Empty;

    /// <summary>
    /// Raised when the state or the message changes, on whichever thread made the change.
    /// </summary>
    public event EventHandler? StateChanged;

    public ModSyncService(ApiDiscoveryService apiDiscoveryService, ModCatalogStore modCatalogStore)
    {
        _apiDiscoveryService = apiDiscoveryService;
        _modCatalogStore = modCatalogStore;
    }

    public ModSyncState State => _state;

    /// <summary>
    /// A short description of the state, for example "Synced 138 mods".
    /// </summary>
    public string Message => _message;

    /// <summary>
    /// Sync with the Api that discovery found. Does nothing when a sync is already running.
    /// </summary>
    public async Task SyncAsync()
    {
        if (!await _syncLock.WaitAsync(0))
            return;

        try
        {
            if (_apiDiscoveryService.Api is not DiscoveredApi api)
            {
                SetState(ModSyncState.Failed, "No mod server found yet");
                return;
            }

            SetState(ModSyncState.Syncing, "Syncing...");

            List<Mod> remoteMods = await FetchModsAsync(api);
            CatalogChanges changes = await UpdateLocalCatalogAsync(remoteMods);
            DownloadResult downloads = await DownloadMissingFilesAsync(api, remoteMods);

            string message = $"Synced {remoteMods.Count} mods ({changes.AddedCount} new, {changes.UpdatedCount} changed, {changes.RemovedCount} removed, {downloads.DownloadedCount} files downloaded)";
            if (downloads.FailedCount > 0)
                SetState(ModSyncState.Failed, $"{message}, {downloads.FailedCount} files failed");
            else
                SetState(ModSyncState.Synced, message);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or IOException)
        {
            Android.Util.Log.Warn(nameof(ModSyncService), $"Syncing failed: {exception}");
            SetState(ModSyncState.Failed, $"Sync failed: {exception.Message}");
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private async Task<List<Mod>> FetchModsAsync(DiscoveredApi api)
    {
        using HttpRequestMessage request = new GetModsRequest().ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<Mod>>(JsonOptions) ?? [];
    }

    // Adds new mods, updates the ones whose revision differs and removes the ones the Api no longer has, together with
    // the local files that no longer belong to them.
    private async Task<CatalogChanges> UpdateLocalCatalogAsync(List<Mod> remoteMods)
    {
        Dictionary<Guid, Mod> localMods = (await _modCatalogStore.GetModsAsync()).ToDictionary(mod => mod.Id);

        int addedCount = 0;
        int updatedCount = 0;
        foreach (Mod remoteMod in remoteMods)
        {
            if (!localMods.TryGetValue(remoteMod.Id, out Mod? localMod))
            {
                addedCount++;
            }
            else if (localMod.Revision != remoteMod.Revision)
            {
                updatedCount++;
                DeleteOutdatedFiles(localMod, remoteMod);
            }
            else
            {
                continue;
            }

            await _modCatalogStore.UpsertModAsync(remoteMod);
        }

        HashSet<Guid> remoteIds = remoteMods.Select(mod => mod.Id).ToHashSet();
        List<Mod> removedMods = localMods.Values.Where(mod => !remoteIds.Contains(mod.Id)).ToList();
        foreach (Mod removedMod in removedMods)
        {
            await _modCatalogStore.RemoveModAsync(removedMod.Id);
            DeleteAllFiles(removedMod);
        }

        return new CatalogChanges(addedCount, updatedCount, removedMods.Count);
    }

    // The preview may have changed with the mod, and a file whose hash differs (or that is gone) is downloaded again.
    private static void DeleteOutdatedFiles(Mod localMod, Mod remoteMod)
    {
        DeleteLocalFile(LocalModStorage.GetPreviewPath(localMod.Id));

        foreach (ModFile localFile in localMod.Files)
        {
            ModFile? remoteFile = remoteMod.Files.FirstOrDefault(file => file.Id == localFile.Id);
            if (remoteFile is null || remoteFile.ContentHash != localFile.ContentHash)
                DeleteLocalFile(LocalModStorage.GetFilePath(localFile.Id));
        }
    }

    private static void DeleteAllFiles(Mod mod)
    {
        DeleteLocalFile(LocalModStorage.GetPreviewPath(mod.Id));

        foreach (ModFile file in mod.Files)
            DeleteLocalFile(LocalModStorage.GetFilePath(file.Id));
    }

    private static void DeleteLocalFile(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }

    // Previews and mod files are downloaded the same way: the small previews first so the library looks right early.
    private async Task<DownloadResult> DownloadMissingFilesAsync(DiscoveredApi api, List<Mod> remoteMods)
    {
        List<FileDownload> missingDownloads = GetPreviewDownloads(remoteMods)
            .Concat(GetModFileDownloads(remoteMods))
            .Where(download => !download.IsOnPhone())
            .ToList();

        int finishedCount = 0;
        int downloadedCount = 0;
        int failedCount = 0;

        using SemaphoreSlim limit = new(DownloadParallelism);
        await Task.WhenAll(missingDownloads.Select(async download =>
        {
            await limit.WaitAsync();
            try
            {
                await DownloadAsync(api, download);
                Interlocked.Increment(ref downloadedCount);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException)
            {
                // One file failing does not stop the others; it is tried again by the next sync.
                Android.Util.Log.Warn(nameof(ModSyncService), $"Downloading {download.Request.Path} failed: {exception.Message}");
                Interlocked.Increment(ref failedCount);
            }
            finally
            {
                int finished = Interlocked.Increment(ref finishedCount);
                SetState(ModSyncState.Syncing, $"Syncing... {finished} of {missingDownloads.Count} files");
                limit.Release();
            }
        }));

        return new DownloadResult(downloadedCount, failedCount);
    }

    private static IEnumerable<FileDownload> GetPreviewDownloads(List<Mod> mods)
    {
        return mods
            .Where(mod => mod.HasPreviewImage)
            .Select(mod => new FileDownload(new GetModPreviewRequest(mod.Id), LocalModStorage.GetPreviewPath(mod.Id), null, null));
    }

    private static IEnumerable<FileDownload> GetModFileDownloads(List<Mod> mods)
    {
        return mods
            .SelectMany(mod => mod.Files.Select(file => new FileDownload(new GetModFileRequest(mod.Id, file.Id), LocalModStorage.GetFilePath(file.Id), file.ContentHash, file.ContentLength)));
    }

    // Written to a temporary file first, so an interrupted download never leaves a half file that counts as present, and
    // checked against the expected hash (when there is one) before it is moved into place.
    private async Task DownloadAsync(DiscoveredApi api, FileDownload download)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(download.TargetPath)!);
        string temporaryPath = $"{download.TargetPath}.download";

        using HttpRequestMessage request = download.Request.ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        try
        {
            string hash = await CopyToFileAsync(response, temporaryPath);

            if (download.ExpectedHash is not null && !string.Equals(hash, download.ExpectedHash, StringComparison.OrdinalIgnoreCase))
                throw new IOException($"The downloaded file has hash {hash}, expected {download.ExpectedHash}.");

            File.Move(temporaryPath, download.TargetPath, overwrite: true);
        }
        catch
        {
            // A failed or interrupted download leaves nothing behind.
            DeleteLocalFile(temporaryPath);
            throw;
        }
    }

    // Returns the SHA-256 (lowercase hex) of what was written.
    private static async Task<string> CopyToFileAsync(HttpResponseMessage response, string path)
    {
        using IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using Stream source = await response.Content.ReadAsStreamAsync();
        await using FileStream target = File.Create(path);

        byte[] buffer = new byte[CopyBufferSize];
        int readCount;
        while ((readCount = await source.ReadAsync(buffer)) > 0)
        {
            hasher.AppendData(buffer, 0, readCount);
            await target.WriteAsync(buffer.AsMemory(0, readCount));
        }

        return Convert.ToHexStringLower(hasher.GetHashAndReset());
    }

    private void SetState(ModSyncState state, string message)
    {
        lock (_stateLock)
        {
            _state = state;
            _message = message;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private sealed class CatalogChanges
    {
        public int AddedCount { get; }

        public int UpdatedCount { get; }

        public int RemovedCount { get; }

        public CatalogChanges(int addedCount, int updatedCount, int removedCount)
        {
            AddedCount = addedCount;
            UpdatedCount = updatedCount;
            RemovedCount = removedCount;
        }
    }

    private sealed class DownloadResult
    {
        public int DownloadedCount { get; }

        public int FailedCount { get; }

        public DownloadResult(int downloadedCount, int failedCount)
        {
            DownloadedCount = downloadedCount;
            FailedCount = failedCount;
        }
    }

    // One file to fetch from the Api: a preview image or a mod's bundle file.
    private sealed class FileDownload
    {
        public ApiRequest Request { get; }

        public string TargetPath { get; }

        /// <summary>
        /// SHA-256 the file must have, or null when the Api does not publish one (previews).
        /// </summary>
        public string? ExpectedHash { get; }

        /// <summary>
        /// The size the file must have, or null when the Api does not publish one (previews).
        /// </summary>
        public long? ExpectedLength { get; }

        public FileDownload(ApiRequest request, string targetPath, string? expectedHash, long? expectedLength)
        {
            Request = request;
            TargetPath = targetPath;
            ExpectedHash = expectedHash;
            ExpectedLength = expectedLength;
        }

        /// <summary>
        /// Whether the file is already on the phone (with the right size, when the size is known).
        /// </summary>
        public bool IsOnPhone()
        {
            FileInfo file = new(TargetPath);

            return file.Exists && (ExpectedLength is null || file.Length == ExpectedLength);
        }
    }
}
