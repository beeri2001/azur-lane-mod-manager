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
        public const string ModServerOtherVersion = "Other version";
        public const string ModServerOtherVersionHint = "Not this app's version: update the older one";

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

        public const string NotBuiltYet = "This part of the app is not built yet.";

        public const string ServerAddressNotEntered = "None entered · searched for automatically";
        public const string StartWithWindows = "Start with Windows";
        public const string StartWithWindowsHint = "Starts the mod server when you sign in to Windows";
        public const string StartWithWindowsNotShipped = "The mod server is not next to this app";
        public const string StartWithWindowsNotChangedTitle = "Starting with Windows was not changed";
        public const string StartWithWindowsNotChangedMessage = "Windows did not allow the change.";
    }
}
