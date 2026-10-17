namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's mod library and a mod's details. The search and the filters say what the phone's say
    /// (<see cref="ModList"/>).
    /// </summary>
    public static class DesktopLibrary
    {
        public const string TileHint = "Browse and search the mods";

        public const string NotConnected = "Not connected to the mod server.";
        public const string LoadFailed = "The mod server's library could not be read.";

        public const string Ship = "Ship or character";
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

        /// <summary>
        /// The title of the list of game files: "Game files · 4".
        /// </summary>
        /// <param name="fileCount">The number of game files the mod replaces.</param>
        public static string GameFiles(int fileCount) =>
            $"Game files · {fileCount}";
    }
}
