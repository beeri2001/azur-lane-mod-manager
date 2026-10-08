namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The mobile app's home page: its buttons, the status chips of Shizuku, the mod server and the library sync, and the
    /// server address dialog.
    /// </summary>
    public static class Home
    {
        public const string ModLibrary = "Mod library";
        public const string OpenAzurLane = "Open Azur Lane";
        public const string AzurLaneNotInstalled = "Azur Lane (EN) is not installed";
        public const string ServerAddress = "Server address";
        public const string ShizukuSettings = "Shizuku settings";
        public const string Settings = "Settings";

        public const string ApiNotFound = "Mod server: not found (tap to search again)";
        public const string ApiSearching = "Mod server: searching...";

        public const string LibraryNotSynced = "Library: not synced yet";
        public const string LibrarySyncing = "Library: Syncing...";

        public const string SyncNoApiFound = "No mod server found yet";
        public const string SyncApiUnreachable = "Sync failed: the mod server did not answer";
        public const string SyncApiError = "Sync failed: the mod server reported an error";
        public const string SyncInvalidAnswer = "Sync failed: the mod server's answer could not be read";
        public const string SyncLocalStorageFailed = "Sync failed: could not save on this phone";
        public const string SyncUnexpected = "Sync failed: something went wrong";

        public const string ServerAddressTitle = "Mod server";
        public const string ServerAddressMessage = "The address of the computer that runs the Api, for example 192.168.1.20 (add the port when it is not the default one: 192.168.1.20:6000)";
        public const string Connect = "Connect";
        public const string CouldNotConnectTitle = "Could not connect";

        /// <param name="state">Shizuku's state, as words.</param>
        public static string ShizukuStatus(string state) =>
            $"Shizuku: {state}";

        /// <param name="host">The address the mod server was found at.</param>
        public static string ApiFound(string host) =>
            $"Mod server: found at {host}";

        /// <param name="doneCount">The files downloaded so far.</param>
        /// <param name="totalCount">All files the sync downloads.</param>
        public static string LibrarySyncingFiles(int doneCount, int totalCount) =>
            $"Library: Syncing... {doneCount} of {totalCount} files";

        /// <param name="result">What the sync did (<see cref="SyncResult"/>).</param>
        public static string LibrarySynced(string result) =>
            $"Library: {result}";

        /// <param name="failure">Why the sync failed, or what it did when it missed some files (<see cref="SyncResultWithFailedFiles"/>).</param>
        public static string LibrarySyncFailed(string failure) =>
            $"Library: {failure} (tap to retry)";

        /// <param name="modCount">The mods in the library after the sync.</param>
        /// <param name="addedModCount">The mods the sync added.</param>
        /// <param name="changedModCount">The mods the sync changed.</param>
        /// <param name="removedModCount">The mods the sync removed.</param>
        /// <param name="downloadedFileCount">The files the sync downloaded.</param>
        public static string SyncResult(int modCount, int addedModCount, int changedModCount, int removedModCount, int downloadedFileCount) =>
            $"Synced {modCount} mods ({addedModCount} new, {changedModCount} changed, {removedModCount} removed, {downloadedFileCount} files downloaded)";

        /// <param name="result">What the sync did (<see cref="SyncResult"/>).</param>
        /// <param name="failedFileCount">The files the sync could not download.</param>
        public static string SyncResultWithFailedFiles(string result, int failedFileCount) =>
            $"{result}, {failedFileCount} files failed";

        /// <param name="address">The address the user entered.</param>
        public static string CouldNotConnectMessage(string address) =>
            $"Nothing at '{address}' answered like the mod server. Check the address, that the Api is running, and that the firewall allows it.";
    }
}
