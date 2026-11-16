using System.Text.Json;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Storage;
using AzurLaneModManager.DesktopApp.ModEditing.Events;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.Storage;

/// <summary>
/// The size of the mod server's library and the space on its disk, as last read, for the mod server's card and the library's maintenance.
/// It is read when the mod server is found, after anything that changes the library's size (an upload, an edit, a copy, a delete, a dropped unfinished upload),
///  and when the library's maintenance page shows; each read publishes <see cref="ModServerStorageChanged"/>.
/// Reading the library's size takes the mod server a while, so it is not polled.
/// </summary>
public sealed class ModServerStorage
{
    private readonly LibraryStorageClient _client;
    private readonly DiskSpaceRules _diskSpaceRules;
    private readonly DesktopApiDiscovery _discovery;
    private readonly IEventBus _eventBus;
    private readonly SemaphoreSlim _readLock = new SemaphoreSlim(1, 1);

    /// <summary>
    /// The storage as last read; null before the first read, when the mod server is not connected, or when the last read failed (<see cref="ReadFailed"/>).
    /// </summary>
    public LibraryStorageInfo? Storage { get; private set; }

    /// <summary>
    /// Whether the last read failed.
    /// </summary>
    public bool ReadFailed { get; private set; }

    /// <summary>
    /// Whether the mod server's disk is almost full (see <see cref="DiskSpaceRules.IsAlmostFull"/>), as last read.
    /// </summary>
    public bool IsDiskAlmostFull => Storage is not null && _diskSpaceRules.IsAlmostFull(Storage.DiskSpace);

    /// <summary>
    /// Below how many gigabytes free the disk is almost full (see <see cref="DiskSpaceRules.AlmostFullGigabytes"/>).
    /// </summary>
    public int AlmostFullGigabytes => _diskSpaceRules.AlmostFullGigabytes;

    public ModServerStorage(LibraryStorageClient client, DiskSpaceRules diskSpaceRules, DesktopApiDiscovery discovery, IEventBus eventBus)
    {
        _client = client;
        _diskSpaceRules = diskSpaceRules;
        _discovery = discovery;
        _eventBus = eventBus;

        eventBus.Subscribe<ApiDiscoveryStateChanged>(_ => ReadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ModsUploaded>(_ => ReadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ModEdited>(_ => ReadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ModCopied>(_ => ReadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ModsDeleted>(_ => ReadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<UnfinishedUploadsChanged>(_ => ReadAsync(), EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Read the storage from the mod server, and say it changed.
    /// Reads close after each other run one after the other, the last wins.
    /// </summary>
    public async Task ReadAsync()
    {
        await _readLock.WaitAsync();
        try
        {
            await ReadFromModServerAsync();
        }
        finally
        {
            _readLock.Release();
        }

        _eventBus.Publish(new ModServerStorageChanged());
    }

    /// <summary>
    /// Save the threshold below which the disk is almost full, and say the storage changed, as <see cref="IsDiskAlmostFull"/> may have.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gigabytes"/> is negative.</exception>
    public void SetAlmostFullGigabytes(int gigabytes)
    {
        _diskSpaceRules.SetAlmostFullGigabytes(gigabytes);
        _eventBus.Publish(new ModServerStorageChanged());
    }

    private async Task ReadFromModServerAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            (Storage, ReadFailed) = (null, false);
            return;
        }

        try
        {
            (Storage, ReadFailed) = (await _client.GetLibraryStorageAsync(api, CancellationToken.None), false);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            (Storage, ReadFailed) = (null, true);
        }
    }
}
