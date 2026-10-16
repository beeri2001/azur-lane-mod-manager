namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's window: its sidebar, its home page, and the sections that are not built yet.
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
        public const string ModServerNotConnected = "Not connected yet";
        public const string ModServerNotConnectedHint = "Connecting comes in a later version";

        public const string UnfinishedUploads = "Unfinished uploads";
        public const string LibraryStorage = "Library storage";
        public const string Unknown = "Unknown";
        public const string NeedsTheModServer = "Shows once the mod server is connected";

        public const string ImportMods = "Import mods";
        public const string ImportModsHint = "Drop a directory or file, or choose one";
        public const string LibraryMaintenance = "Library maintenance";
        public const string LibraryMaintenanceHint = "Leftover directories in the mod server's library";

        public const string NotBuiltYet = "This part of the app is not built yet.";
    }
}
