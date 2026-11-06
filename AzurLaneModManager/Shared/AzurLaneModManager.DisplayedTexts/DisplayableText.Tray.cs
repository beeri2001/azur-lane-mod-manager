namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The Windows tray program that runs the mod server: its icon's tooltip, its menu and its notifications.
    /// </summary>
    public static class Tray
    {
        public const string Starting = "Mod server · Starting";
        public const string CouldNotStart = "Mod server · Could not start";
        public const string OpenDesktopApp = "Open the desktop app";
        public const string StartWithWindows = "Start with Windows";
        public const string Stop = "Stop";
        public const string StartFailedTitle = "The mod server could not start";
        public const string StartFailedDetail = "Something went wrong while it started. Stop it and start it again to retry.";
        public const string DesktopAppNotOpenedTitle = "The desktop app could not be opened";
        public const string DesktopAppNotOpenedDetail = "Start it from where it is installed.";
        public const string StartWithWindowsNotChangedTitle = "Starting with Windows was not changed";
        public const string StartWithWindowsNotChangedDetail = "Windows did not allow the change.";
        public const string CatalogUnavailable = "Mod server · Mod catalog unavailable";
        public const string CatalogUnavailableTitle = "The mod server cannot open its mod catalog";
        public const string CatalogOfAnotherKindDetail = "The file its settings name as the catalog is another kind of database, so it was left alone. Point the setting at the catalog.";
        public const string CatalogTooOldDetail = "The catalog is from a version too old to bring up to date, so it was left alone. Move it away and import the mods again.";
        public const string CatalogFromNewerVersionDetail = "A newer version of the mod server has updated the catalog, so this one leaves it alone. Install that version or a newer one.";

        /// <summary>
        /// The tooltip while the mod server runs: "Mod server · Running on port 5050".
        /// </summary>
        /// <param name="port">The port it listens on.</param>
        public static string Running(int port) =>
            $"Mod server · Running on port {port}";

        /// <summary>
        /// The tooltip when another program has the port: "Mod server · Port 5050 is in use".
        /// </summary>
        /// <param name="port">The port the mod server wanted.</param>
        public static string PortInUse(int port) =>
            $"Mod server · Port {port} is in use";

        /// <summary>
        /// The notification when another program has the port.
        /// </summary>
        /// <param name="port">The port the mod server wanted.</param>
        public static string PortInUseDetail(int port) =>
            $"Another program already uses port {port}, possibly a mod server started another way. Close it, or give this one another port in its settings.";
    }
}
