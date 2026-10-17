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
