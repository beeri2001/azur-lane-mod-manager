namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// Checks on how a sync ended.
/// </summary>
internal static class SyncAssert
{
    /// <summary>
    /// The sync ended as synced.
    /// Returns what it did.
    /// </summary>
    public static ModSyncResult Synced(ModSyncStatus status)
    {
        Assert.Equal(ModSyncState.Synced, status.State);
        Assert.Null(status.Failure);

        return Assert.IsType<ModSyncResult>(status.Result);
    }

    /// <summary>
    /// The sync ran to its end, but some files failed.
    /// Returns what it did.
    /// </summary>
    public static ModSyncResult FilesFailed(ModSyncStatus status)
    {
        Assert.Equal(ModSyncState.Failed, status.State);
        Assert.Equal(ModSyncFailure.FilesFailed, status.Failure);

        return Assert.IsType<ModSyncResult>(status.Result);
    }

    /// <summary>
    /// The sync ran to its end, but skipped some mods the Api's answer describes in a way the phone refuses.
    /// Returns what it did.
    /// </summary>
    public static ModSyncResult ModsSkipped(ModSyncStatus status)
    {
        Assert.Equal(ModSyncState.Failed, status.State);
        Assert.Equal(ModSyncFailure.ModsSkipped, status.Failure);

        return Assert.IsType<ModSyncResult>(status.Result);
    }

    /// <summary>
    /// The sync failed for <paramref name="failure"/> before it could finish.
    /// </summary>
    public static void Failed(ModSyncFailure failure, ModSyncStatus status)
    {
        Assert.Equal(ModSyncState.Failed, status.State);
        Assert.Equal(failure, status.Failure);
        Assert.Null(status.Result);
    }

    /// <summary>
    /// The counts of a finished sync, in the order of the arguments.
    /// </summary>
    public static void Counts(ModSyncResult result, int modCount, int addedModCount, int changedModCount, int removedModCount, int downloadedFileCount, int failedFileCount)
    {
        Assert.Equal(modCount, result.ModCount);
        Assert.Equal(addedModCount, result.AddedModCount);
        Assert.Equal(changedModCount, result.ChangedModCount);
        Assert.Equal(removedModCount, result.RemovedModCount);
        Assert.Equal(downloadedFileCount, result.DownloadedFileCount);
        Assert.Equal(failedFileCount, result.FailedFileCount);
    }
}
