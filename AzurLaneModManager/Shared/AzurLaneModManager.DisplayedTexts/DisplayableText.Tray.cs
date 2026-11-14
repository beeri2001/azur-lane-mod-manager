namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The Windows tray program that runs the mod server: its icon's tooltip, its menu and its notifications.
    /// </summary>
    public static class Tray
    {
        public const string Starting = "Mod server · starting…";
        public const string CouldNotStart = "Mod server · could not start";
        public const string OpenDesktopApp = "Open desktop app";
        public const string StartWithWindows = "Start with Windows";
        public const string Stop = "Stop";
        public const string StartFailedTitle = "Mod server could not start";
        public const string StartFailedDetail = "Something went wrong while starting. Click Stop in the tray menu, then start the mod server again.";
        public const string DesktopAppNotOpenedTitle = "Could not open desktop app";
        public const string DesktopAppNotOpenedDetail = "Start it from where it is installed.";
        public const string StartWithWindowsNotChangedTitle = "Could not change start with Windows";
        public const string StartWithWindowsNotChangedDetail = "Windows did not allow the change.";
        public const string CatalogUnavailable = "Mod server · mod catalog unavailable";
        public const string CatalogUnavailableTitle = "Mod server cannot open its mod catalog";
        public const string CatalogOfAnotherKindDetail = "The catalog file named in the mod server's settings file is another kind of database, so it was left alone. Change that setting to the mod catalog's file.";
        public const string CatalogTooOldDetail = "The catalog is from a version too old to bring up to date, so it was left alone. Move it away and import the mods again.";
        public const string CatalogFromNewerVersionDetail = "A newer version of the mod server has updated the catalog, so this one leaves it alone. Install that version or a newer one.";

        /// <summary>
        /// The tooltip while the mod server runs: "Mod server · running on port 36363".
        /// </summary>
        /// <param name="port">The port it listens on.</param>
        public static string Running(int port) =>
            $"Mod server · running on port {port}";

        /// <summary>
        /// The tooltip when another program has the port: "Mod server · port 36363 in use".
        /// </summary>
        /// <param name="port">The port the mod server wanted.</param>
        public static string PortInUse(int port) =>
            $"Mod server · port {port} in use";

        /// <summary>
        /// The notification when another program has the port.
        /// </summary>
        /// <param name="port">The port the mod server wanted.</param>
        public static string PortInUseDetail(int port) =>
            $"Another program already uses port {port}, perhaps another mod server. Close it, or set another port in the mod server's settings file.";
    }
}
