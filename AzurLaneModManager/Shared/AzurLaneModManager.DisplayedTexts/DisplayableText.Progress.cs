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

        /// <param name="doneCount">The files done so far.</param>
        /// <param name="totalCount">All files of the job.</param>
        public static string FileCount(int doneCount, int totalCount) =>
            $"{doneCount} of {totalCount} files";
    }
}
