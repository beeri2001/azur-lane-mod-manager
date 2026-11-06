namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's window: its sidebar, its home page, its settings, and the sections that are not built yet.
    /// </summary>
    public static class Desktop
    {
        public const string AppNameFirstLine = "Azur Lane";
        public const string AppNameSecondLine = "Mod Manager";

        public const string Home = "Home";
        public const string ModLibrary = "Mod library";
        public const string Import = "Import";
        public const string Settings = "Settings";

        public const string ModServer = "Mod server";
        public const string ModServerSearching = "Searching…";
        public const string ModServerSearchingHint = "On this PC and the network";
        public const string ModServerStarting = "Starting…";
        public const string ModServerStartingHint = "Shipped with this app";
        public const string ModServerConnected = "Connected";
        public const string ModServerNotFound = "Not found";
        public const string ModServerNotFoundHint = "Click to search again";
        public const string ModServerVersionMismatch = "Version mismatch";
        public const string ModServerVersionMismatchHint = "App and mod server differ";

        public const string UnfinishedUploads = "Unfinished uploads";
        public const string UnfinishedUploadsNone = "None";
        public const string UnfinishedUploadsNoneHint = "Every upload was finished";
        public const string UnfinishedUploadsHint = "Click to see them on the import page";
        public const string UnfinishedUploadsNotConnected = "Not connected to the mod server";
        public const string UnfinishedUploadsReadFailed = "Could not be read from the mod server";

        /// <summary>
        /// The unfinished uploads' card: "2 left".
        /// </summary>
        public static string UnfinishedUploadsCount(int count) =>
            $"{count} left";
        public const string LibraryStorage = "Library storage";
        public const string Unknown = "Unknown";
        public const string ComesLater = "Comes in a later version";

        public const string ImportMods = "Import mods";
        public const string ImportModsHint = "Drop a directory or file, or choose one";
        public const string LibraryMaintenance = "Library maintenance";
        public const string LibraryMaintenanceHint = "Leftover directories in the mod server's library";

        public const string Library = "Library";
        public const string Maintenance = "Maintenance";
        public const string LeftoverDirectories = "Leftover directories";
        public const string LeftoverDirectoriesExplanation = "Directories in the mod server's library that belong to no mod, for example after an upload that was cut short. Deleting them frees the space; no mod loses anything.";
        public const string LeftoverDirectoriesNone = "No leftover directories";
        public const string LeftoverDirectoriesLoading = "Looking…";
        public const string LeftoverDirectoriesNotConnected = "Not connected to the mod server";
        public const string LeftoverDirectoriesReadFailed = "Could not be read from the mod server";
        public const string LeftoverDirectoryEmpty = "empty";
        public const string DeleteLeftoversTitle = "Delete the leftover directories?";
        public const string DeleteLeftoversAccept = "Delete";
        public const string DeleteLeftoversCancel = "Keep them";
        public const string LeftoversNotDeletedTitle = "Not deleted";
        public const string LeftoversDeleteFailed = "The mod server could not be reached, or failed. Try again.";

        /// <summary>
        /// The settings' maintenance row: "3 leftover directories · 412 MB".
        /// </summary>
        public static string LeftoverDirectoriesSummary(int count, long byteCount) =>
            $"{LeftoverDirectoryCount(count)} · {ModEditing.Size(byteCount)}";

        /// <summary>
        /// One leftover directory's line: "5 files · 318 MB", or "empty".
        /// </summary>
        public static string LeftoverDirectoryDetail(int fileCount, long byteCount) =>
            fileCount == 0 ? LeftoverDirectoryEmpty : $"{(fileCount == 1 ? "1 file" : $"{fileCount} files")} · {ModEditing.Size(byteCount)}";

        /// <summary>
        /// The delete button: "Delete all 3 · 412 MB".
        /// </summary>
        public static string DeleteLeftovers(int count, long byteCount) =>
            $"Delete all {count} · {ModEditing.Size(byteCount)}";

        /// <summary>
        /// The question before deleting: "3 leftover directories (412 MB) will be deleted from the mod server's library."
        /// </summary>
        public static string DeleteLeftoversMessage(int count, long byteCount) =>
            $"{LeftoverDirectoryCount(count)} ({ModEditing.Size(byteCount)}) will be deleted from the mod server's library.";

        /// <summary>
        /// After a delete that left some: "2 directories could not be deleted: a file in them may be in use.
        /// Try again in a moment."
        /// </summary>
        public static string LeftoversPartlyDeleted(int failedCount) =>
            $"{(failedCount == 1 ? "1 directory" : $"{failedCount} directories")} could not be deleted: a file in them may be in use. Try again in a moment.";

        private static string LeftoverDirectoryCount(int count) =>
            count == 1 ? "1 leftover directory" : $"{count} leftover directories";

        public const string NotBuiltYet = "This part of the app is not built yet.";

        public const string ServerAddressNotEntered = "None entered · searched for automatically";
        public const string StartWithWindows = "Start with Windows";
        public const string StartWithWindowsHint = "Starts the mod server when you sign in to Windows";
        public const string StartWithWindowsNotShipped = "The mod server is not next to this app";
        public const string StartWithWindowsNotChangedTitle = "Starting with Windows was not changed";
        public const string StartWithWindowsNotChangedMessage = "Windows did not allow the change.";

        /// <summary>
        /// The title of the dialog after an action failed: "Saving the mod's details failed".
        /// </summary>
        /// <param name="actionName">One of the names in <see cref="Actions"/>.</param>
        public static string CommandFailedTitle(string actionName) =>
            $"{actionName} failed";

        public const string OpenErrorLog = "Open the error log";

        public const string FailureServerUnreachable = "The mod server could not be reached.";
        public const string FailureServerRefused = "The mod server refused it.";
        public const string FailureServerCatalogUnavailable = "The mod server cannot open its mod catalog. Its tray icon or window says why.";
        public const string FailureDatabaseRefused = "This app's list of failed uploads was left as it is: it belongs to another version of the app, or the file is not this app's.";
        public const string FailureAccessDenied = "Windows did not allow access to a file or directory.";
        public const string FailureFileMissing = "A file or directory it needed is not there.";
        public const string FailureFileUnusable = "A file could not be read or written. It may be in use.";
        public const string FailureUnexpected = "Something unexpected went wrong.";

        /// <summary>
        /// After an action failed: why, two empty lines, and where the error log is, with the path on a line of its own.
        /// </summary>
        /// <param name="reason">One of the failure texts, such as <see cref="FailureServerUnreachable"/>.</param>
        /// <param name="logDirectory">The error log's directory.</param>
        public static string CommandFailedMessage(string reason, string logDirectory) =>
            $"{reason}\n\n\nThe details are in the error log:\n{logDirectory}";
    }
}
