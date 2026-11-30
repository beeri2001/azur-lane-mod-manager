namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// What a sync that ran to its end did.
/// </summary>
public sealed class ModSyncResult
{
    /// <summary>
    /// How many of the Api's mods the sync took over: all of them, except the skipped ones.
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

    /// <summary>
    /// How many of the Api's mods were left out because the phone refuses how the answer describes them (a file path that leaves the mod's directory).
    /// A new one is not added; a changed one stays at the version the phone already has.
    /// </summary>
    public int SkippedModCount { get; }

    public ModSyncResult(int modCount, int addedModCount, int changedModCount, int removedModCount, int downloadedFileCount, int failedFileCount, int skippedModCount)
    {
        ModCount = modCount;
        AddedModCount = addedModCount;
        ChangedModCount = changedModCount;
        RemovedModCount = removedModCount;
        DownloadedFileCount = downloadedFileCount;
        FailedFileCount = failedFileCount;
        SkippedModCount = skippedModCount;
    }
}
