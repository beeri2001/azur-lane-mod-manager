namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The settings page, and the dialog that asks for the mod server's address.
    /// </summary>
    public static class Settings
    {
        public const string Title = "Settings";

        public const string Appearance = "Appearance";
        public const string Theme = "Theme";
        public const string ThemeFollowPhone = "Follow phone";
        public const string ThemeLight = "Light";
        public const string ThemeDark = "Dark";

        public const string Connections = "Connections";
        public const string ServerAddress = "Mod server address";
        public const string ServerSearching = "Searching…";
        public const string ServerNotFound = "Not found";
        public const string ServerAddressTitle = "Mod server";
        public const string ServerAddressMessage = "The address of the computer that runs the Api, for example 192.168.1.20 (add the port when it is not the default one: 192.168.1.20:6000)";
        public const string Connect = "Connect";
        public const string CouldNotConnectTitle = "Could not connect";
        public const string Shizuku = "Shizuku";

        /// <summary>
        /// The line under "Mod server address" when the app found the server by itself.
        /// </summary>
        /// <param name="address">The server's address, for example "192.168.1.20:5050".</param>
        public static string ServerFoundAutomatically(string address) =>
            $"Found automatically · {address}";

        /// <summary>
        /// The line under "Mod server address" when the server is at the address the user entered.
        /// </summary>
        /// <param name="address">The server's address, for example "192.168.1.20:5050".</param>
        public static string ServerAtEnteredAddress(string address) =>
            $"Entered by hand · {address}";

        /// <param name="address">The address the user entered.</param>
        public static string CouldNotConnectMessage(string address) =>
            $"Nothing at '{address}' answered like the mod server. Check the address, that the Api is running, and that the firewall allows it.";
    }
}
