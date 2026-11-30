namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// Where the sync with the Api stands: its state and how it ended.
/// Its progress is in the progress service, as the operation <see cref="ModSyncProgressKind.Sync"/>.
/// </summary>
public sealed class ModSyncStatus
{
    public ModSyncState State { get; }

    /// <summary>
    /// What the sync did, when it ran to its end; also set when it ended with <see cref="ModSyncFailure.FilesFailed"/> or <see cref="ModSyncFailure.ModsSkipped"/>.
    /// </summary>
    public ModSyncResult? Result { get; }

    /// <summary>
    /// Why the sync failed, while the state is <see cref="ModSyncState.Failed"/>.
    /// </summary>
    public ModSyncFailure? Failure { get; }

    private ModSyncStatus(ModSyncState state, ModSyncResult? result, ModSyncFailure? failure)
    {
        State = state;
        Result = result;
        Failure = failure;
    }

    /// <summary>
    /// Creates the status for each point of a sync.
    /// </summary>
    public static class Factory
    {
        public static ModSyncStatus NotStarted() =>
            new ModSyncStatus(ModSyncState.NotStarted, null, null);

        public static ModSyncStatus Started() =>
            new ModSyncStatus(ModSyncState.Syncing, null, null);

        public static ModSyncStatus Synced(ModSyncResult result) =>
            new ModSyncStatus(ModSyncState.Synced, result, null);

        /// <summary>
        /// The sync ran to its end, so the result says what it did, but some files are still missing.
        /// </summary>
        public static ModSyncStatus FilesFailed(ModSyncResult result) =>
            new ModSyncStatus(ModSyncState.Failed, result, ModSyncFailure.FilesFailed);

        /// <summary>
        /// The sync ran to its end, so the result says what it did, but it skipped some mods; some files may be missing too.
        /// </summary>
        public static ModSyncStatus ModsSkipped(ModSyncResult result) =>
            new ModSyncStatus(ModSyncState.Failed, result, ModSyncFailure.ModsSkipped);

        public static ModSyncStatus Failed(ModSyncFailure failure) =>
            new ModSyncStatus(ModSyncState.Failed, null, failure);
    }
}
