using System.Globalization;

namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The Windows tray program that runs the mod server: its icon's tooltip, its menu and its notifications.
    /// </summary>
    public static class Tray
    {
        public const string Starting = "Starting…";
        public const string CouldNotStart = "Could not start";
        public const string OpenDesktopApp = "Open desktop app";
        public const string StartWithWindows = "Start with Windows";
        public const string OpenSettingsFile = "Open settings file";
        public const string Update = "Update";
        public const string Restart = "Restart";
        public const string Stop = "Stop";
        public const string StartFailedTitle = "Mod server could not start";
        public const string StartFailedDetail = "Something went wrong while starting. Click Restart in the tray menu.";
        public const string SettingsFileNotOpenedTitle = "Could not open settings file";
        public const string SettingsFileNotOpenedDetail = "Windows could not open it or its directory.";
        public const string DesktopAppNotOpenedTitle = "Could not open desktop app";
        public const string DesktopAppNotOpenedDetail = "Start it from where it is installed.";
        public const string StartWithWindowsNotChangedTitle = "Could not change start with Windows";
        public const string StartWithWindowsNotChangedDetail = "Windows did not allow the change.";
        public const string NotUpdatedTitle = "Could not update mod server";
        public const string NotUpdatedDetail = "Update could not be unpacked or started, so the mod server keeps running as it was. Update again.";
        public const string CatalogUnavailable = "Mod catalogue unavailable";
        public const string CatalogUnavailableTitle = "Mod server cannot open its mod catalogue";
        public const string CatalogOfAnotherKindDetail = "The catalogue file named in the mod server's settings file is another kind of database, so it was left alone. Change that setting to the mod catalogue's file, then click Restart in the tray menu.";
        public const string CatalogTooOldDetail = "The catalogue is from a version too old to bring up to date, so it was left alone. Move it away and import the mods again.";
        public const string CatalogFromNewerVersionDetail = "A newer version of the mod server has updated the catalogue, so this one leaves it alone. Install that version or a newer one.";

        /// <summary>
        /// The state (tooltip and menu) while the mod server runs: "Running on port 36363".
        /// </summary>
        /// <param name="port">The port it listens on.</param>
        public static string Running(int port) =>
            $"Running on port {port}";

        /// <summary>
        /// The menu item once the mod server has been restarted: "Restart (last: 2026-01-01 23:59:59)".
        /// </summary>
        /// <param name="lastRestart">When it was last restarted, in local time.</param>
        public static string RestartWithLast(DateTime lastRestart) =>
            $"Restart (last: {lastRestart.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)})";

        /// <summary>
        /// The state (tooltip and menu) when another program has the port: "Port 36363 in use".
        /// </summary>
        /// <param name="port">The port the mod server wanted.</param>
        public static string PortInUse(int port) =>
            $"Port {port} in use";

        /// <summary>
        /// The notification when another program has the port.
        /// </summary>
        /// <param name="port">The port the mod server wanted.</param>
        public static string PortInUseDetail(int port) =>
            $"Another program already uses port {port}, perhaps another mod server. Close it, or set another port in the mod server's settings file. Then click Restart in the tray menu.";
    }
}
