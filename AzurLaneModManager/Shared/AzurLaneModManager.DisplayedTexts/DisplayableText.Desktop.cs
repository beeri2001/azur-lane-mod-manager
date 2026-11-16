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
        public const string ModServerSearchingHint = "On this device and network";
        public const string ModServerStarting = "Starting…";
        public const string ModServerStartingHint = "Installed with this app";
        public const string ModServerConnected = "Connected";
        public const string ModServerChecking = "Checking connection…";
        public const string ModServerNotFound = "Not found";
        public const string ModServerNotFoundHint = "Click to search again";
        public const string ModServerVersionMismatch = "Version mismatch";
        public const string ModServerVersionMismatchHint = "Update apps";

        /// <summary>
        /// The mod server's card when its disk is almost full: "Mod server's disk almost full: 3.2 GB free".
        /// </summary>
        public static string ModServerDiskAlmostFull(long freeBytes) =>
            $"Mod server's disk almost full: {ModEditing.Size(freeBytes)} free";

        public const string UnfinishedUploads = "Unfinished uploads";
        public const string UnfinishedUploadsNone = "None";
        public const string UnfinishedUploadsNoneHint = "All uploads finished";
        public const string UnfinishedUploadsHint = "Click to view on import page";
        public const string UnfinishedUploadsNotConnected = "Not connected to mod server";
        public const string UnfinishedUploadsReadFailed = "Could not read from mod server";

        /// <summary>
        /// The unfinished uploads' card: "2 left".
        /// </summary>
        public static string UnfinishedUploadsCount(int count) =>
            $"{count} left";
        public const string Unknown = "Unknown";

        public const string ImportMods = "Import mods";
        public const string ImportModsHint = "Drop a directory or file, or choose one";
        public const string LibraryMaintenance = "Library maintenance";
        public const string LibraryMaintenanceHint = "Storage and leftover directories of mod server's library";

        public const string Library = "Library";
        public const string Maintenance = "Maintenance";
        public const string LibraryStorage = "Storage";
        public const string LibraryStorageLoading = "Reading…";
        public const string LibraryStorageNotConnected = "Not connected to mod server";
        public const string LibraryStorageReadFailed = "Could not read from mod server";
        public const string DiskSpaceUnknown = "Disk: free space unknown";

        /// <summary>
        /// The storage's first line: "Library: 12.4 GB".
        /// </summary>
        public static string LibrarySize(long byteCount) =>
            $"Library: {ModEditing.Size(byteCount)}";

        /// <summary>
        /// The storage's second line: "Disk: 3.2 GB free of 500 GB".
        /// </summary>
        public static string DiskSpace(long freeBytes, long totalBytes) =>
            $"Disk: {ModEditing.Size(freeBytes)} free of {ModEditing.Size(totalBytes)}";

        public const string DiskAlmostFull = "Warn when disk is almost full";
        public const string DiskAlmostFullNever = "Never";
        public const string DiskAlmostFullTitle = "Disk almost full";
        public const string DiskAlmostFullMessage = "Warn when the mod server's disk has less free space than this, in GB.\nEnter 0 to never warn.";
        public const string DiskAlmostFullSave = "Save";
        public const string DiskAlmostFullNotValidTitle = "Not a valid amount";
        public const string DiskAlmostFullNotValidMessage = "Enter a whole number of GB, such as 5, or 0 to never warn.";

        /// <summary>
        /// The threshold row's detail: "Below 5 GB free".
        /// </summary>
        public static string DiskAlmostFullBelow(int gigabytes) =>
            $"Below {gigabytes} GB free";

        public const string LeftoverDirectories = "Leftover directories";
        public const string LeftoverDirectoriesExplanation = "Directories in the mod server's library that belong to no mod or unfinished upload. They are left when an import or a delete is cut short. Deleting them frees space, and no mod loses anything.";
        public const string LeftoverDirectoriesNone = "No leftover directories";
        public const string LeftoverDirectoriesLoading = "Looking…";
        public const string LeftoverDirectoriesNotConnected = "Not connected to mod server";
        public const string LeftoverDirectoriesReadFailed = "Could not read from mod server";
        public const string LeftoverDirectoryEmpty = "empty";
        public const string DeleteLeftoversTitle = "Delete leftover directories?";
        public const string DeleteLeftoversAccept = "Delete";
        public const string DeleteLeftoversCancel = "Keep";
        public const string LeftoversNotDeletedTitle = "Not deleted";
        public const string LeftoversDeleteFailed = "Mod server could not be reached or could not delete them. Try again.";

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

        public const string NotBuiltYet = "Not built yet";

        public const string ServerAddressNotEntered = "None entered · searching automatically";
        public const string StartWithWindows = "Start with Windows";
        public const string StartWithWindowsHint = "Starts the mod server at Windows sign-in";
        public const string StartWithWindowsNotShipped = "Mod server not found next to this app";
        public const string StartWithWindowsNotChangedTitle = "Could not change start with Windows";
        public const string StartWithWindowsNotChangedMessage = "Windows did not allow the change.";

        /// <summary>
        /// The title of the dialog after an action failed: "Save mod details failed".
        /// </summary>
        /// <param name="actionName">One of the names in <see cref="Actions"/>.</param>
        public static string CommandFailedTitle(string actionName) =>
            $"{actionName} failed";

        public const string OpenErrorLog = "Open error log";

        public const string FailureServerUnreachable = "Mod server could not be reached.";
        public const string FailureServerRefused = "Mod server refused it.";
        public const string FailureServerCatalogUnavailable = "Mod server cannot open its mod catalog. Its tray icon or window says why.";
        public const string FailureDatabaseRefused = "The list of mods not imported was left as it is. It belongs to another version of the app, or is not this app's.";
        public const string FailureAccessDenied = "Windows did not allow access to a file or directory.";
        public const string FailureFileMissing = "A file or directory it needed is not there.";
        public const string FailureFileUnusable = "A file could not be read or written. It may be in use.";
        public const string FailureUnexpected = "Something went wrong.";

        /// <summary>
        /// After an action failed: why, two empty lines, and where the error log is, with the path on a line of its own.
        /// </summary>
        /// <param name="reason">One of the failure texts, such as <see cref="FailureServerUnreachable"/>.</param>
        /// <param name="logDirectory">The error log's directory.</param>
        public static string CommandFailedMessage(string reason, string logDirectory) =>
            $"{reason}\n\n\nDetails are in the error log:\n{logDirectory}";
    }
}
