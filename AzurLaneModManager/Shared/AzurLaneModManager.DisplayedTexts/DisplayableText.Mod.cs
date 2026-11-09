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
        public const string StatusNoLongerApplied = "No longer applied";
        public const string StatusInstalledOutdated = "Installed · outdated";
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
        /// The ships a mod is for, with its kind: "Abercrombie (static)".
        /// </summary>
        /// <param name="ships">The ships' names (<see cref="ShipNames"/>).</param>
        /// <param name="kind">The mod's kind, for example its type or subtype.</param>
        public static string Subject(string ships, string kind) =>
            $"{ships} ({kind})";

        /// <summary>
        /// The names of a mod's ships, in their order: "Takao, Atago".
        /// </summary>
        /// <param name="names">Each ship's name (<see cref="UnknownShip"/> for a ship without one).</param>
        public static string ShipNames(IEnumerable<string> names) =>
            string.Join(", ", names);

        /// <summary>
        /// A ship whose name is not known (the ships are not loaded yet, or do not have it): "Ship 30311".
        /// </summary>
        /// <param name="shipId">The game's id of the ship.</param>
        public static string UnknownShip(int shipId) =>
            $"Ship {shipId}";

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
