namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's mod library and a mod's details.
    /// The search and the filters say what the phone's say (<see cref="ModList"/>).
    /// With mods selected, a bar adds a tag to them or deletes them.
    /// </summary>
    public static class DesktopLibrary
    {
        public const string TileHint = "Browse and search the mods";

        public const string NotConnected = "Not connected to the mod server.";
        public const string NotConnectedTitle = "Not connected to the mod server";
        public const string NotConnectedHint = "The mods cannot be shown until the app finds the mod server.";
        public const string VersionMismatch = "The app and the mod server are different versions.";
        public const string VersionMismatchTitle = "Version mismatch";
        public const string VersionMismatchHint = "This app only works with a mod server of its own version. Install the same release of both, then search again.";
        public const string SearchAgain = "Search again";
        public const string LoadFailed = "The mod server's library could not be read.";
        public const string CatalogUnavailable = "The mod server cannot open its mod catalog.";
        public const string CatalogUnavailableTitle = "The mod server cannot open its mod catalog";
        public const string CatalogUnavailableHint = "It left the catalog as it is, and its tray icon or window says why. Fix that, then search again.";

        public const string Ship = "Ship";
        public const string Ships = "Ships";
        public const string Type = "Type";
        public const string SubType = "Subtype";
        public const string Description = "Description";
        public const string Authors = "Authors";
        public const string Source = "Source";
        public const string Tags = "Tags";

        /// <summary>
        /// What an empty field shows.
        /// </summary>
        public const string None = "None";

        public const string AddTag = "Add tag";
        public const string TagPlaceholder = "Tag";
        public const string Add = "Add";
        public const string Cancel = "Cancel";
        public const string Delete = "Delete";
        public const string StopSelecting = "Stop selecting";
        public const string DeleteKeep = "Keep them";
        public const string NotDeletedTitle = "Not every mod was deleted";
        public const string TagNotAddedTitle = "Not every mod got the tag";
        public const string SelectionNotConnectedTitle = "Not connected";

        /// <summary>
        /// "3 mods selected", on the selection bar.
        /// </summary>
        public static string SelectedCount(int count) =>
            count == 1 ? "1 mod selected" : $"{count} mods selected";

        /// <summary>
        /// "Select all 218": selects every mod the search and the filters show.
        /// </summary>
        public static string SelectAll(int count) =>
            $"Select all {count}";

        public static string DeleteTitle(int count) =>
            count == 1 ? "Delete 1 mod?" : $"Delete {count} mods?";

        public static string DeleteMessage(int count) =>
            count == 1
                ? "The mod and its files are deleted from the mod server, and from phones when they sync next. This cannot be undone."
                : $"These {count} mods and their files are deleted from the mod server, and from phones when they sync next. This cannot be undone.";

        public static string NotDeleted(int count) =>
            $"{ModCount(count)} not deleted: a file in use (a phone downloading it, for example), or the mod server could not be reached. Try again in a moment.";

        public static string TagNotAdded(int count) =>
            $"{ModCount(count)} not changed: being edited elsewhere, or the mod server could not be reached. Try again in a moment.";

        /// <summary>
        /// The title of the list of game files: "Game files · 4".
        /// </summary>
        /// <param name="fileCount">The number of game files the mod replaces.</param>
        public static string GameFiles(int fileCount) =>
            $"Game files · {fileCount}";

        /// <summary>
        /// The title of the list of unused files: "Additional files · 3".
        /// </summary>
        /// <param name="fileCount">The number of files kept with the mod that are never installed.</param>
        public static string UnusedFiles(int fileCount) =>
            $"Additional files · {fileCount}";

        private static string ModCount(int count) =>
            count == 1 ? "1 mod was" : $"{count} mods were";
    }
}
