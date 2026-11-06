namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The mobile app's home page: the status cards of Shizuku, the mod server and the library sync (a title, the state and one hint line each), the library tile and
    ///  the game button.
    /// The Shizuku card's state texts are in <see cref="Shizuku"/>.
    /// </summary>
    public static class Home
    {
        public const string Settings = "Settings";

        public const string ShizukuTitle = "Shizuku";
        public const string ShizukuReadyHint = "Game files writable";
        public const string ShizukuNotInstalledHint = "Tap to set it up";
        public const string ShizukuNotRunningHint = "Tap to start it";
        public const string ShizukuPermissionRequiredHint = "Tap to allow";
        public const string ShizukuPermissionDeniedHint = "Tap to fix";

        public const string ApiTitle = "Mod server";
        public const string ApiConnected = "Connected";
        public const string ApiSearching = "Searching…";
        public const string ApiSearchingHint = "Looking on this network";
        public const string ApiNotFound = "Not found";
        public const string ApiNotFoundHint = "Tap to search again";
        public const string ApiVersionMismatch = "Version mismatch";
        public const string ApiVersionMismatchHint = "App and mod server differ";

        public const string SyncTitle = "Library sync";
        public const string SyncNotSynced = "Not synced yet";
        public const string SyncNotSyncedHint = "Tap to sync";
        public const string SyncSyncing = "Syncing…";
        public const string SyncSyncingHint = "Fetching the latest mods";
        public const string SyncUpToDate = "Up to date";
        public const string SyncFilesFailed = "Some files failed";
        public const string SyncFailed = "Sync failed";

        public const string SyncNoApiFound = "No mod server found";
        public const string SyncApiVersionMismatch = "App and mod server versions differ";
        public const string SyncApiUnreachable = "The mod server did not answer";
        public const string SyncApiError = "The mod server reported an error";
        public const string SyncInvalidAnswer = "The mod server's answer could not be read";
        public const string SyncLocalStorageFailed = "Could not save on this phone";
        public const string SyncApiCatalogUnavailable = "The mod server cannot open its catalog";
        public const string SyncPhoneCatalogRefused = "This phone's mod catalog cannot be opened";
        public const string LibraryCatalogOfAnotherKind = "The mod catalog file is not this app's";
        public const string LibraryCatalogTooOld = "Mod catalog too old · clear the app's data";
        public const string LibraryCatalogFromNewerVersion = "Mod catalog from a newer version · update the app";
        public const string SyncUnexpected = "Something went wrong";

        public const string ModLibrary = "Mod library";
        public const string OpenAzurLane = "Open Azur Lane";
        public const string AzurLaneNotInstalled = "Azur Lane is not installed";

        /// <summary>
        /// The hint of a sync that ran to its end: "36 mods · 5 files downloaded", or "36 mods · no changes".
        /// </summary>
        /// <param name="modCount">The mods in the library after the sync.</param>
        /// <param name="changeCount">The mods the sync added, changed or removed.</param>
        /// <param name="downloadedFileCount">The files the sync downloaded.</param>
        public static string SyncResult(int modCount, int changeCount, int downloadedFileCount)
        {
            if (changeCount == 0 && downloadedFileCount == 0)
                return $"{Count(modCount, "mod", "mods")} · no changes";

            return $"{Count(modCount, "mod", "mods")} · {Count(downloadedFileCount, "file", "files")} downloaded";
        }

        /// <param name="failedFileCount">The files the sync could not download.</param>
        public static string SyncFilesFailedHint(int failedFileCount) =>
            $"{Count(failedFileCount, "file", "files")} not downloaded · tap to retry";

        /// <param name="reason">Why the sync failed, one of the sync failure texts.</param>
        public static string SyncFailedHint(string reason) =>
            $"{reason} · tap to retry";

        /// <summary>
        /// The line on the library tile: "36 mods · 2 installed".
        /// </summary>
        /// <param name="modCount">The mods in the library.</param>
        /// <param name="installedCount">How many of them are installed.</param>
        public static string LibraryCounts(int modCount, int installedCount) =>
            $"{Count(modCount, "mod", "mods")} · {installedCount} installed";

        private static string Count(int count, string singular, string plural) =>
            count == 1 ? $"1 {singular}" : $"{count} {plural}";
    }
}
