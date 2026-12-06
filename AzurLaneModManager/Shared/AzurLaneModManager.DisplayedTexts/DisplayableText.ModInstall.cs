namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// Why installing or uninstalling a mod did not happen, as the mod's details show it.
    /// </summary>
    public static class ModInstall
    {
        public const string Unexpected = "Something went wrong. Try again.";
        public const string AzurLaneNotInstalled = "Azur Lane is not installed.";
        public const string AzurLaneRunning = "Close Azur Lane before installing or uninstalling mods.";

        /// <param name="modName">The mod the user wants to install.</param>
        /// <param name="conflictNames">The installed mods in the way (<see cref="Common.QuotedNames"/>).</param>
        public static string Conflict(string modName, string conflictNames) =>
            $"'{modName}' replaces the same game files as {conflictNames}.";

        /// <param name="modName">The mod the user wants to install.</param>
        /// <param name="fileCount">How many modded game files no library mod has the install would replace.</param>
        public static string UnknownModdedFiles(string modName, int fileCount) =>
            $"'{modName}' replaces {ModdedFiles(fileCount)} that no mod in the library has. {NotBroughtBack(modName, fileCount)}";

        /// <param name="modName">The mod the user wants to install.</param>
        /// <param name="conflictNames">The installed mods in the way (<see cref="Common.QuotedNames"/>).</param>
        /// <param name="fileCount">How many modded game files no library mod has the install would replace.</param>
        public static string ConflictAndUnknownModdedFiles(string modName, string conflictNames, int fileCount) =>
            $"'{modName}' replaces the same game files as {conflictNames}, and {ModdedFiles(fileCount)} that no mod in the library has. {NotBroughtBack(modName, fileCount)}";

        private static string ModdedFiles(int fileCount) =>
            fileCount == 1 ? "1 modded game file" : $"{fileCount} modded game files";

        private static string NotBroughtBack(string modName, int fileCount) =>
            $"Uninstalling '{modName}' later does not bring {(fileCount == 1 ? "that file" : "those files")} back.";

        /// <param name="modName">The mod.</param>
        public static string Busy(string modName) =>
            $"'{modName}' is already being installed or uninstalled. Try again in a moment.";

        /// <param name="modName">The mod.</param>
        public static string NotFullySynced(string modName) =>
            $"'{modName}' is not fully on this device yet. Sync the library on the home page, then try again.";

        /// <param name="modName">The mod.</param>
        public static string InstallFailed(string modName) =>
            $"Could not install '{modName}'.";

        /// <param name="modName">The mod.</param>
        public static string UninstallFailed(string modName) =>
            $"Could not uninstall '{modName}'.";
    }
}
