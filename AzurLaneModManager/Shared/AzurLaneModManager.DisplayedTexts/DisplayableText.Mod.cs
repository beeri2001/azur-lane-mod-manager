namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// Texts about one mod that the mod library and the mod's details both show: its status and how it is described.
    /// </summary>
    public static class Mod
    {
        public const string StatusNotInstalled = "Not installed";
        public const string StatusInstalled = "Installed";
        public const string StatusBrokenInstall = "Broken install";
        public const string StatusNoLongerApplied = "No longer installed";
        public const string StatusInstalledOutdated = "Update available";
        public const string StatusDeletedOnModServer = "Deleted from mod server";
        public const string StatusNotFullySynced = "Not fully synced";
        public const string StatusInstalling = "Installing…";
        public const string StatusUninstalling = "Uninstalling…";
        public const string StatusCleaningUp = "Cleaning up…";
        public const string StatusUnknown = "Unknown · Shizuku unavailable";

        /// <summary>
        /// The placeholder letter of a mod without a name.
        /// </summary>
        public const string UnknownInitial = "?";

        /// <summary>
        /// The ships or characters a mod is for, with its kind: "Abercrombie (static)".
        /// </summary>
        /// <param name="ships">The names of the ships or characters (<see cref="ShipOrCharacterNames"/>).</param>
        /// <param name="kind">The mod's kind, for example its type or subtype.</param>
        public static string Subject(string ships, string kind) =>
            $"{ships} ({kind})";

        /// <summary>
        /// The names of a mod's ships or characters, in their order: "Takao, Atago".
        /// </summary>
        /// <param name="names">Each one's name (<see cref="UnknownShipOrCharacter"/> for one without a name).</param>
        public static string ShipOrCharacterNames(IEnumerable<string> names) =>
            string.Join(", ", names);

        /// <summary>
        /// A ship or character whose name is not known (the ships and characters are not loaded yet, or do not have it): "#30311".
        /// </summary>
        /// <param name="shipOrCharacterId">The game's id of the ship or character.</param>
        public static string UnknownShipOrCharacter(int shipOrCharacterId) =>
            $"#{shipOrCharacterId}";

        /// <param name="fileCount">The number of game files the mod replaces.</param>
        public static string FileCount(int fileCount) =>
            fileCount == 1 ? "1 file" : $"{fileCount} files";

        /// <summary>
        /// The line under a mod's name on its card: "Abercrombie (static) · 2 files".
        /// </summary>
        /// <param name="subject">What the mod is (<see cref="Subject"/>, or only its kind).</param>
        /// <param name="fileCount">The number of files (<see cref="FileCount"/>).</param>
        public static string CardSubtitle(string subject, string fileCount) =>
            $"{subject} · {fileCount}";
    }
}
