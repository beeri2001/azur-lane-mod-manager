namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The import from Android, as the phone shows it: the modded files in the game that no library mod has, on the home page's card and in the settings.
    /// </summary>
    public static class GameFileImport
    {
        public const string CardTitle = "Mods found in the game";
        public const string SendForImport = "Send to mod server for import";
        public const string NotNow = "Not now";
        public const string Close = "Close";

        public const string SettingsSection = "Game files";
        public const string ScanTitle = "Scan game files for unknown mods";
        public const string ScanHint = "Finds modded files in the game that no mod in your library has.";
        public const string Scanning = "Scanning the game's files…";
        public const string NoneFound = "No modded files found that your library does not have.";
        public const string GameNotInstalled = "Azur Lane is not installed.";
        public const string GameFilesUnreachable = "The game's files could not be reached. Check that Shizuku is running.";
        public const string GameNeverStarted = "Start Azur Lane once, then scan again.";
        public const string ReadFailed = "The game's files could not be read. Try again.";

        public const string NoModServer = "No mod server was found. Connect to one, then send again.";
        public const string NoRoom = "The mod server's disk does not have room for these files.";

        public static string Paintings(int count) =>
            count == 1 ? "1 painting" : $"{count} paintings";

        public static string PaintingFaces(int count) =>
            count == 1 ? "1 painting face" : $"{count} painting faces";

        public static string ShipyardIcons(int count) =>
            count == 1 ? "1 shipyard icon" : $"{count} shipyard icons";

        public static string Live2DModels(int count) =>
            count == 1 ? "1 Live2D model" : $"{count} Live2D models";

        public static string SpinePaintings(int count) =>
            count == 1 ? "1 Spine painting" : $"{count} Spine paintings";

        public static string LoadingScreens(int count) =>
            count == 1 ? "1 loading screen" : $"{count} loading screens";

        public static string GalleryPictures(int count) =>
            count == 1 ? "1 gallery picture" : $"{count} gallery pictures";

        /// <summary>
        /// The kinds of files joined into one list: "180 paintings, 30 painting faces and 2 other files".
        /// </summary>
        public static string Kinds(IReadOnlyList<string> kinds) =>
            kinds.Count <= 1 ? string.Concat(kinds) : $"{string.Join(", ", kinds.Take(kinds.Count - 1))} and {kinds[^1]}";

        /// <summary>
        /// The other files, after the named kinds: "12 other files".
        /// </summary>
        public static string OtherFiles(int count) =>
            count == 1 ? "1 other file" : $"{count} other files";

        /// <summary>
        /// What the scan found that was not sent yet: "212 modded files that no mod in your library has: 180 paintings, 30 painting faces and 2 other files (1.4 GB)."
        /// </summary>
        /// <param name="fileCount">How many files.</param>
        /// <param name="kinds">The kinds of files with their counts, already joined ("180 paintings, 30 painting faces and 2 other files").</param>
        /// <param name="size">Their size together (<see cref="ModEditing.Size"/>).</param>
        public static string Found(int fileCount, string kinds, string size) =>
            $"{(fileCount == 1 ? "1 modded file" : $"{fileCount} modded files")} that no mod in your library has: {kinds} ({size}).";

        /// <summary>
        /// The settings row after a scan: how many files were found, and how many of them were not sent yet.
        /// </summary>
        public static string FoundInSettings(int fileCount, string size, int newCount) =>
            $"{(fileCount == 1 ? "1 modded file" : $"{fileCount} modded files")} that no mod in your library has ({size}). "
            + (newCount == 0 ? "All of them were sent to the mod server." : $"{newCount} not sent to the mod server yet.");

        /// <param name="fileCount">How many files are being sent.</param>
        public static string Sending(int fileCount) =>
            $"Sending {(fileCount == 1 ? "1 file" : $"{fileCount} files")} to the mod server…";

        /// <summary>
        /// The end of a send that tried every file.
        /// </summary>
        public static string Sent(int sentCount, int failedCount) =>
            $"Sent {(sentCount == 1 ? "1 file" : $"{sentCount} files")} to the mod server. Import them with the desktop app."
            + (failedCount == 0 ? string.Empty : $" {(failedCount == 1 ? "1 file" : $"{failedCount} files")} could not be sent; they are offered again at the next scan.");

        /// <param name="sentCount">How many files were sent before the connection was lost.</param>
        public static string ModServerLost(int sentCount) =>
            $"The connection to the mod server was lost after {(sentCount == 1 ? "1 file" : $"{sentCount} files")}. Send again to send the rest.";

        /// <param name="sentCount">How many files were sent before the game's files could no longer be reached.</param>
        public static string GameFilesLost(int sentCount) =>
            $"The game's files could no longer be reached after {(sentCount == 1 ? "1 file" : $"{sentCount} files")}. Check that Shizuku is running, then send again.";
    }
}
