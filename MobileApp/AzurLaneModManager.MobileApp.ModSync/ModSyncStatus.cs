namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// Where the sync with the Api stands: its state, the progress while it downloads, and how it ended.
/// </summary>
public sealed class ModSyncStatus
{
    public ModSyncState State { get; }

    /// <summary>
    /// How many of the files to download are done (downloaded or failed); zero until the first one is.
    /// </summary>
    public int FinishedFileCount { get; }

    /// <summary>
    /// How many files this sync downloads; zero until it knows.
    /// </summary>
    public int FileCount { get; }

    /// <summary>
    /// What the sync did, when it ran to its end; also set when it ended with <see cref="ModSyncFailure.FilesFailed"/>.
    /// </summary>
    public ModSyncResult? Result { get; }

    /// <summary>
    /// Why the sync failed, while the state is <see cref="ModSyncState.Failed"/>.
    /// </summary>
    public ModSyncFailure? Failure { get; }

    private ModSyncStatus(ModSyncState state, int finishedFileCount, int fileCount, ModSyncResult? result, ModSyncFailure? failure)
    {
        State = state;
        FinishedFileCount = finishedFileCount;
        FileCount = fileCount;
        Result = result;
        Failure = failure;
    }

    /// <summary>
    /// Creates the status for each point of a sync.
    /// </summary>
    public static class Factory
    {
        public static ModSyncStatus NotStarted() =>
            new ModSyncStatus(ModSyncState.NotStarted, 0, 0, null, null);

        public static ModSyncStatus Started() =>
            new ModSyncStatus(ModSyncState.Syncing, 0, 0, null, null);

        public static ModSyncStatus Downloading(int finishedFileCount, int fileCount) =>
            new ModSyncStatus(ModSyncState.Syncing, finishedFileCount, fileCount, null, null);

        public static ModSyncStatus Synced(ModSyncResult result) =>
            new ModSyncStatus(ModSyncState.Synced, 0, 0, result, null);

        // The sync ran to its end, so the result says what it did, but some files are still missing.
        public static ModSyncStatus FilesFailed(ModSyncResult result) =>
            new ModSyncStatus(ModSyncState.Failed, 0, 0, result, ModSyncFailure.FilesFailed);

        public static ModSyncStatus Failed(ModSyncFailure failure) =>
            new ModSyncStatus(ModSyncState.Failed, 0, 0, null, failure);
    }
}
