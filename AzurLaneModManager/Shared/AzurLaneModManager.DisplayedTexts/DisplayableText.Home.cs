using System.Globalization;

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
        public const string ShizukuNotInstalledHint = "Tap to set up";
        public const string ShizukuNotRunningHint = "Tap to start";
        public const string ShizukuPermissionRequiredHint = "Tap to allow";
        public const string ShizukuPermissionDeniedHint = "Tap to fix";

        public const string ApiTitle = "Mod server";
        public const string ApiConnected = "Connected";
        public const string ApiSearching = "Searching…";
        public const string ApiChecking = "Checking connection…";
        public const string ApiSearchingHint = "On local network";
        public const string ApiNotFound = "Not found";
        public const string ApiNotFoundHint = "Tap to search again";
        public const string ApiVersionMismatch = "Version mismatch";
        public const string ApiVersionMismatchHint = "Update apps";
        public const string ApiPermissionRequired = "Permission needed";
        public const string ApiPermissionRequiredHint = "Tap to allow";

        public const string SyncTitle = "Library sync";
        public const string SyncNotSynced = "Not synced yet";
        public const string SyncNotSyncedHint = "Tap to sync";
        public const string SyncLastSynced = "Last synced";
        public const string SyncSyncing = "Syncing…";
        public const string SyncSyncingHint = "Fetching new mods";
        public const string SyncUpToDate = "Up to date";
        public const string SyncFilesFailed = "Some files failed";
        public const string SyncModsSkipped = "Some mods skipped";
        public const string SyncFailed = "Sync failed";

        public const string SyncNoApiFound = "No mod server found";
        public const string SyncApiVersionMismatch = "Version mismatch · update apps";
        public const string SyncApiPermissionRequired = "Allow access on Mod server card";
        public const string SyncApiUnreachable = "Mod server not answering";
        public const string SyncApiError = "Mod server error";
        public const string SyncInvalidAnswer = "Unreadable answer from mod server";
        public const string SyncLocalStorageFailed = "Could not save on this device";
        public const string SyncApiCatalogUnavailable = "Mod server cannot open its mod catalogue";
        public const string SyncPhoneCatalogRefused = "Cannot open mod catalogue on this device";
        public const string LibraryCatalogOfAnotherKind = "Mod catalogue of another app · clear app data";
        public const string LibraryCatalogTooOld = "Mod catalogue too old · clear app data";
        public const string LibraryCatalogFromNewerVersion = "Mod catalogue from newer version · update app";
        public const string SyncUnexpected = "Something went wrong";

        public const string ModLibrary = "Mod library";
        public const string OpenAzurLane = "Open Azur Lane";
        public const string AzurLaneNotInstalled = "Azur Lane not installed";

        /// <summary>
        /// The hint under <see cref="SyncLastSynced"/>: "Today 09:41", or "18 Dec 09:41" for another day.
        /// The time is written the way the device writes times.
        /// </summary>
        /// <param name="lastSync">When the last sync was, in local time.</param>
        /// <param name="now">The local time now.</param>
        public static string SyncLastSyncedHint(DateTime lastSync, DateTime now)
        {
            // The month's name is English, like every other text of the apps.
            string day = lastSync.Date == now.Date ? "Today" : lastSync.ToString("d MMM", CultureInfo.InvariantCulture);

            return $"{day} {lastSync:t}";
        }

        /// <summary>
        /// The hint of a sync that ran to its end: "36 mods · 5 files downloaded", "36 mods · 2 changed" (no file downloaded), or "36 mods · no changes".
        /// </summary>
        /// <param name="modCount">The mods in the library after the sync.</param>
        /// <param name="changeCount">The mods the sync added, changed or removed.</param>
        /// <param name="downloadedFileCount">The files the sync downloaded.</param>
        public static string SyncResult(int modCount, int changeCount, int downloadedFileCount)
        {
            if (changeCount == 0 && downloadedFileCount == 0)
                return $"{Count(modCount, "mod", "mods")} · no changes";

            if (downloadedFileCount == 0)
                return $"{Count(modCount, "mod", "mods")} · {changeCount} changed";

            return $"{Count(modCount, "mod", "mods")} · {Count(downloadedFileCount, "file", "files")} downloaded";
        }

        /// <param name="failedFileCount">The files the sync could not download.</param>
        public static string SyncFilesFailedHint(int failedFileCount) =>
            $"{Count(failedFileCount, "file", "files")} not downloaded · tap to retry";

        /// <summary>
        /// The hint of a sync that skipped mods: "1 mod skipped · invalid data from mod server", or "1 mod skipped · 2 files not downloaded" when files failed too.
        /// </summary>
        /// <param name="skippedModCount">The mods the sync left out because the mod server described them in a way this device refuses.</param>
        /// <param name="failedFileCount">The files the sync could not download.</param>
        public static string SyncModsSkippedHint(int skippedModCount, int failedFileCount)
        {
            if (failedFileCount == 0)
                return $"{Count(skippedModCount, "mod", "mods")} skipped · invalid data from mod server";

            return $"{Count(skippedModCount, "mod", "mods")} skipped · {Count(failedFileCount, "file", "files")} not downloaded";
        }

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
