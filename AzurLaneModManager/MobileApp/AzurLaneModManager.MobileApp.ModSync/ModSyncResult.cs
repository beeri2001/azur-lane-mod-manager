namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// What a sync that ran to its end did.
/// </summary>
public sealed class ModSyncResult
{
    /// <summary>
    /// How many mods the Api has, and so the phone too after the sync.
    /// </summary>
    public int ModCount { get; }

    public int AddedModCount { get; }

    public int ChangedModCount { get; }

    public int RemovedModCount { get; }

    public int DownloadedFileCount { get; }

    /// <summary>
    /// How many files could not be downloaded; the next sync tries them again.
    /// </summary>
    public int FailedFileCount { get; }

    public ModSyncResult(int modCount, int addedModCount, int changedModCount, int removedModCount, int downloadedFileCount, int failedFileCount)
    {
        ModCount = modCount;
        AddedModCount = addedModCount;
        ChangedModCount = changedModCount;
        RemovedModCount = removedModCount;
        DownloadedFileCount = downloadedFileCount;
        FailedFileCount = failedFileCount;
    }
}
