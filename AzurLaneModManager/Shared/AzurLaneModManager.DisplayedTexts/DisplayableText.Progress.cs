namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The floating progress window: the titles of the jobs it shows, their counts, what each works on, and its buttons.
    /// </summary>
    public static class Progress
    {
        public const string Title = "Progress";
        public const string Done = "Done";
        public const string Minimise = "Minimise";
        public const string ShowProgress = "Show progress";

        /// <summary>
        /// The title of a job the app has no text for.
        /// </summary>
        public const string UnknownJob = "Working";

        public const string SyncingLibrary = "Syncing library";
        public const string InstallingMod = "Installing mod";
        public const string UninstallingMod = "Uninstalling mod";
        public const string InstallingFavourites = "Installing mods";
        public const string UninstallingFavourites = "Uninstalling mods";
        public const string FindingInstalledMods = "Finding installed mods";
        public const string ScanningGameFiles = "Scanning game files";
        public const string SendingGameFiles = "Sending game files";
        public const string ListingGameFiles = "Listing game files";
        public const string UploadingMods = "Uploading mods";
        public const string SavingMod = "Saving mod";
        public const string DeletingMods = "Deleting mods";
        public const string ExportingMods = "Exporting mods";
        public const string DownloadingGameFiles = "Downloading game files";
        public const string UpdatingOnlineResources = "Updating online resources";

        /// <param name="modName">The mod being installed.</param>
        public static string Installing(string modName) =>
            $"Installing {modName}";

        /// <param name="modName">The mod being uninstalled.</param>
        public static string Uninstalling(string modName) =>
            $"Uninstalling {modName}";

        // The line under a job's bar: what the job works on right now.
        public const string FetchingModList = "Fetching mod list";
        public const string UpdatingLibrary = "Updating library";
        public const string ModServerFetchingShipAndSkinLists = "Mod server is fetching ship and skin lists";

        /// <param name="modName">The mod whose preview or file is downloaded.</param>
        public static string Downloading(string modName) =>
            $"Downloading {modName}";

        /// <param name="modName">The mod whose files and preview are sent to the mod server.</param>
        public static string Uploading(string modName) =>
            $"Uploading {modName}";

        /// <param name="filePath">The game file sent to the mod server, for example "AssetBundles/painting/belfast_tex".</param>
        public static string UploadingFile(string filePath) =>
            $"Uploading {filePath}";

        public const string UploadingPreview = "Uploading preview";

        /// <param name="filePath">The game file the phone sent, downloaded from the mod server, for example "AssetBundles/painting/belfast_tex".</param>
        public static string DownloadingFile(string filePath) =>
            $"Downloading {filePath}";

        /// <param name="modName">The mod whose files and preview are written into the export's directory.</param>
        public static string Exporting(string modName) =>
            $"Exporting {modName}";

        /// <param name="filePath">The file written into the game, for example "painting/belfast_tex".</param>
        public static string Writing(string filePath) =>
            $"Writing {filePath}";

        /// <param name="filePath">The game file read to compare it with what was sent before, for example "painting/belfast_tex".</param>
        public static string Reading(string filePath) =>
            $"Reading {filePath}";

        /// <param name="filePath">The game file sent to the mod server, for example "painting/belfast_tex".</param>
        public static string Sending(string filePath) =>
            $"Sending {filePath}";

        /// <param name="filePath">The file removed from the game, for example "painting/belfast_tex".</param>
        public static string Removing(string filePath) =>
            $"Removing {filePath}";

        /// <param name="modName">The installed mod compared with the game's files.</param>
        public static string Checking(string modName) =>
            $"Checking {modName}";

        /// <param name="doneCount">The files done so far.</param>
        /// <param name="totalCount">All files of the job.</param>
        public static string FileCount(int doneCount, int totalCount) =>
            totalCount == 1 ? $"{doneCount} of 1 file" : $"{doneCount} of {totalCount} files";

        /// <param name="doneCount">The mods done so far.</param>
        /// <param name="totalCount">All mods of the job.</param>
        public static string ModCount(int doneCount, int totalCount) =>
            totalCount == 1 ? $"{doneCount} of 1 mod" : $"{doneCount} of {totalCount} mods";
    }
}
