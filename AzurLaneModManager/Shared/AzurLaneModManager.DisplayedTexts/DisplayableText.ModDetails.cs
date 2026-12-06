namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The details of one mod.
    /// </summary>
    public static class ModDetails
    {
        public const string Title = "Mod details";
        public const string Back = "Back";

        public const string Install = "Install";
        public const string InstallAnyway = "Install anyway";
        public const string Uninstall = "Uninstall";
        public const string Update = "Update";

        public const string About = "About";
        public const string Authors = "Authors";
        public const string Files = "Files";

        public const string NoDescription = "No description";
        public const string UnknownAuthors = "Unknown";

        /// <summary>
        /// The mod's type with its subtype: "skin, static".
        /// </summary>
        /// <param name="category">The mod's type.</param>
        /// <param name="subCategory">The mod's subtype.</param>
        public static string Kind(string category, string subCategory) =>
            $"{category}, {subCategory}";

        /// <summary>
        /// The line under the mod's name: "Belfast · skin, live2d · 4 files", without the first part for a mod that is not about any ship or character.
        /// </summary>
        /// <param name="ships">The names of the ships or characters the mod is for (<see cref="Mod.ShipOrCharacterNames"/>), or empty when there are none.</param>
        /// <param name="kind">The mod's type, with its subtype when it has one (<see cref="Kind"/>).</param>
        /// <param name="fileCount">The number of files (<see cref="Mod.FileCount"/>).</param>
        public static string Summary(string ships, string kind, string fileCount) =>
            string.IsNullOrEmpty(ships) ? $"{kind} · {fileCount}" : $"{ships} · {kind} · {fileCount}";

        /// <summary>
        /// What the files row says while the list is closed: "4 game files".
        /// </summary>
        /// <param name="fileCount">The number of game files the mod replaces.</param>
        public static string GameFileCount(int fileCount) =>
            fileCount == 1 ? "1 game file" : $"{fileCount} game files";

        /// <param name="conflictNames">The installed mods in the way (<see cref="Common.QuotedNames"/>).</param>
        public static string ReplaceAndInstall(string conflictNames) =>
            $"Replace {conflictNames} and install";
    }
}
