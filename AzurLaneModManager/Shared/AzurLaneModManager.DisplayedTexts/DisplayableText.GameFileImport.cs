namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The import from Android, as the phone shows it: the modded files in the game that the library doesn't know, on the home page's card and in the settings.
    /// </summary>
    public static class GameFileImport
    {
        public const string CardTitle = "Mods found in Azur Lane";
        public const string SendForImport = "Send to mod server";
        public const string NotNow = "Not now";
        public const string Close = "Close";

        public const string SettingsSection = "Game files";
        public const string ScanTitle = "Scan for unknown mods";
        public const string ScanHint = "Finds modded game files that the library doesn't know.";
        public const string Scanning = "Scanning game files…";
        public const string NoneFound = "No unknown modded files found.";
        public const string GameNotInstalled = "Azur Lane is not installed.";
        public const string GameFilesUnreachable = "Game files could not be reached. Check that Shizuku is running.";
        public const string GameNeverStarted = "Azur Lane has no game files yet. Start it once, then scan again.";
        public const string ReadFailed = "Game files could not be read. Try again.";

        public const string OfferAgainTitle = "Offer sent files again";
        public const string NothingSent = "No files were sent to the mod server yet.";

        public const string NoModServer = "No mod server found. Connect to one, then send again.";
        public const string NoRoom = "Mod server's disk does not have room for these files. Free some space on it, then send again.";

        /// <summary>
        /// What the scan found that was not sent yet: "Found 212 modded files not known by mods in the library (1.4 GB)."
        /// </summary>
        /// <param name="fileCount">How many files.</param>
        /// <param name="size">Their size together (<see cref="ModEditing.Size"/>).</param>
        public static string Found(int fileCount, string size) =>
            $"Found {(fileCount == 1 ? "1 modded file" : $"{fileCount} modded files")} not known by mods in the library ({size}).";

        /// <summary>
        /// The settings row after a scan: how many files were found, and how many of them were not sent yet.
        /// </summary>
        public static string FoundInSettings(int fileCount, string size, int newCount) =>
            $"{(fileCount == 1 ? "1 modded file" : $"{fileCount} modded files")} that the library doesn't know ({size}). "
            + (newCount == 0 ? $"{(fileCount == 1 ? "It was" : "All were")} sent to the mod server." : $"{newCount} not sent to the mod server yet.");

        /// <summary>
        /// The settings row that forgets which files were sent: how many that are.
        /// </summary>
        public static string SentCount(int sentCount) =>
            $"{(sentCount == 1 ? "1 file was" : $"{sentCount} files were")} sent to the mod server. Tap to offer {(sentCount == 1 ? "it" : "them")} again.";

        /// <summary>
        /// The card while it sends, in place of its buttons: "Sending 120 of 3433 files…".
        /// </summary>
        public static string SendProgress(int sentCount, int fileCount) =>
            $"Sending {sentCount} of {(fileCount == 1 ? "1 file" : $"{fileCount} files")}…";

        /// <summary>
        /// The end of a send that tried every file.
        /// </summary>
        public static string Sent(int sentCount, int failedCount) =>
            (sentCount == 0 ? string.Empty : $"Sent {(sentCount == 1 ? "1 file" : $"{sentCount} files")} to the mod server. Import {(sentCount == 1 ? "it" : "them")} with the desktop app.")
            + (failedCount == 0 ? string.Empty : $"{(sentCount == 0 ? string.Empty : " ")}{(failedCount == 1 ? "1 file could not be sent. It is" : $"{failedCount} files could not be sent. They are")} offered again at the next scan.");

        /// <param name="sentCount">How many files were sent before the connection was lost.</param>
        public static string ModServerLost(int sentCount) =>
            sentCount == 0
                ? "Mod server could not be reached. Send again."
                : $"Connection to the mod server was lost after {(sentCount == 1 ? "1 file" : $"{sentCount} files")}. Send again to send the rest.";

        /// <param name="sentCount">How many files were sent before the game's files could no longer be reached.</param>
        public static string GameFilesLost(int sentCount) =>
            sentCount == 0
                ? "Game files could not be reached. Check that Shizuku is running, then send again."
                : $"Game files could no longer be reached after {(sentCount == 1 ? "1 file" : $"{sentCount} files")}. Check that Shizuku is running, then send again.";
    }
}
