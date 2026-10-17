namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's import: choosing what to import, and the review of the mods it proposes.
    /// </summary>
    public static class Import
    {
        public const string Intro = "The app reads what you give it, proposes the mods it finds, and you check them before anything is uploaded.";
        public const string DropHere = "Drop a directory or a file here";
        public const string DropHint = "A mod's directory, a directory full of mods, or a single bundle";
        public const string ChooseDirectory = "Choose a directory…";
        public const string ChooseFile = "Choose a file…";
        public const string NotFound = "There is nothing at that place any more.";

        public const string ReviewTitle = "Check the proposed mods";
        public const string NoMods = "No mods were found here.";
        public const string NoCategory = "No category yet";
        public const string PickAMod = "Choose a mod on the left to check it.";

        public const string ImportThisMod = "Import this mod";
        public const string Checked = "Checked";
        public const string MarkAllChecked = "Mark all as checked";
        public const string Name = "Name";
        public const string Category = "Category";
        public const string SubCategory = "How it is animated";
        public const string GameDirectory = "Game directory";
        public const string Files = "Files";
        public const string GameDirectoryUnknown = "game directory unknown";

        public const string Skin = "Skin";
        public const string LoadingScreen = "Loading screen";
        public const string LoginScreen = "Login screen";
        public const string Static = "Static";
        public const string Dynamic = "Dynamic";
        public const string Live2D = "Live2D";

        public const string StateReady = "Ready";
        public const string StateToCheck = "Needs a look";
        public const string StateInvalid = "Cannot be uploaded yet";
        public const string StateExcluded = "Left out";

        public const string NotConnected = "Not connected to the mod server: names already on it are not checked.";
        public const string TakenNamesFailed = "The mod server's names could not be read, so they are not checked.";

        public const string ProblemNameMissing = "Give the mod a name.";
        public const string ProblemNameUsedTwice = "Another mod in this import has the same name; give one of them another name.";
        public const string ProblemNameTaken = "The mod server already has a mod, or an unfinished upload, with this name. Rename this one, or leave it out.";
        public const string ProblemCategoryMissing = "Choose what kind of mod it is.";
        public const string ProblemCategoryUnknown = "Its category is not one the app knows; choose one.";
        public const string ProblemSubCategoryMissing = "Choose how the skin is animated.";
        public const string ProblemSubCategoryUnknown = "Its subcategory does not fit its category; choose again.";
        public const string ProblemGameDirectoryMissing = "A bundle without a game directory: choose the directory it belongs in.";
        public const string ProblemNotChecked = "Split from a dump, so its name is the game's own code. Give it a readable name if you like, and tick Checked.";

        /// <summary>
        /// The count of mods in one state, on the review's chips: "11 ready".
        /// </summary>
        public static string ReadyCount(int count) =>
            $"{count} ready";

        public static string ToCheckCount(int count) =>
            $"{count} to check";

        public static string InvalidCount(int count) =>
            $"{count} invalid";

        /// <summary>
        /// The line in the review's bottom bar: "11 of 14 mods will be uploaded · 2 need a look · 1 cannot be uploaded yet".
        /// </summary>
        /// <param name="readyCount">The mods that are ready.</param>
        /// <param name="includedCount">The mods that are imported (not left out).</param>
        /// <param name="toCheckCount">The mods that only need the user's check.</param>
        /// <param name="invalidCount">The mods with a problem to fix.</param>
        public static string UploadSummary(int readyCount, int includedCount, int toCheckCount, int invalidCount)
        {
            string summary = includedCount == 1 ? $"{readyCount} of 1 mod will be uploaded" : $"{readyCount} of {includedCount} mods will be uploaded";
            if (toCheckCount > 0)
                summary += toCheckCount == 1 ? " · 1 needs a look" : $" · {toCheckCount} need a look";

            if (invalidCount > 0)
                summary += $" · {invalidCount} cannot be uploaded yet";

            return summary;
        }

        /// <summary>
        /// While the chosen directory or file is read: "Reading D:\Mods\AL Modpack…".
        /// </summary>
        /// <param name="path">The chosen directory or file.</param>
        public static string Reading(string path) =>
            $"Reading {path}…";

        /// <summary>
        /// The chosen directory or file could not be read.
        /// </summary>
        /// <param name="path">The chosen directory or file.</param>
        public static string ReadFailed(string path) =>
            $"{path} could not be read.";

        /// <summary>
        /// The line under a proposed mod's name: "skin, live2d · 7 files".
        /// </summary>
        /// <param name="kind">The mod's category and subcategory (<see cref="ModDetails.Kind"/>), or <see cref="NoCategory"/>.</param>
        /// <param name="fileCount">The number of game files.</param>
        public static string ProposedModDetails(string kind, int fileCount) =>
            $"{kind} · {Mod.FileCount(fileCount)}";

        /// <summary>
        /// What the review found: "14 mods found · 6 left out".
        /// </summary>
        /// <param name="modCount">The number of proposed mods.</param>
        /// <param name="issueCount">The number of files and directories that are not part of a proposed mod.</param>
        public static string Found(int modCount, int issueCount)
        {
            string mods = modCount == 1 ? "1 mod found" : $"{modCount} mods found";

            return issueCount == 0 ? mods : $"{mods} · {issueCount} left out";
        }
    }
}
