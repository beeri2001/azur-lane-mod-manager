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
            $"'{modName}' replaces the same game files as {conflictNames}, which must be uninstalled first.";

        /// <param name="modName">The mod.</param>
        public static string Busy(string modName) =>
            $"'{modName}' is already being installed or uninstalled. Try again in a moment.";

        /// <param name="modName">The mod.</param>
        public static string NotFullySynced(string modName) =>
            $"'{modName}' is not completely on this phone yet. Sync the library, then try again.";

        /// <param name="modName">The mod.</param>
        public static string InstallFailed(string modName) =>
            $"Could not install '{modName}'.";

        /// <param name="modName">The mod.</param>
        public static string UninstallFailed(string modName) =>
            $"Could not uninstall '{modName}'.";
    }
}
