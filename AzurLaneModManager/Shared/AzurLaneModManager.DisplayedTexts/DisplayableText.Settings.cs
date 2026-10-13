namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The settings page, and the dialog that asks for the mod server's address.
    /// </summary>
    public static class Settings
    {
        public const string Title = "Settings";

        public const string Theme = "Theme";
        public const string ThemeExplanation = "Follow the phone's setting, or always use the light or the dark theme.";
        public const string ThemeFollowPhone = "Follow phone";
        public const string ThemeLight = "Light";
        public const string ThemeDark = "Dark";

        public const string Connections = "Connections";
        public const string ServerAddress = "Server address";
        public const string ServerAddressTitle = "Mod server";
        public const string ServerAddressMessage = "The address of the computer that runs the Api, for example 192.168.1.20 (add the port when it is not the default one: 192.168.1.20:6000)";
        public const string Connect = "Connect";
        public const string CouldNotConnectTitle = "Could not connect";
        public const string Shizuku = "Shizuku";

        /// <param name="address">The address the user entered.</param>
        public static string CouldNotConnectMessage(string address) =>
            $"Nothing at '{address}' answered like the mod server. Check the address, that the Api is running, and that the firewall allows it.";
    }
}
