namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The floating progress window: the titles of the jobs it shows, their counts, and its buttons.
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

        public const string SyncingLibrary = "Syncing the library";
        public const string InstallingMod = "Installing a mod";
        public const string UninstallingMod = "Uninstalling a mod";
        public const string CheckingInstalledMods = "Checking the installed mods";

        /// <param name="modName">The mod being installed.</param>
        public static string Installing(string modName) =>
            $"Installing {modName}";

        /// <param name="modName">The mod being uninstalled.</param>
        public static string Uninstalling(string modName) =>
            $"Uninstalling {modName}";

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
