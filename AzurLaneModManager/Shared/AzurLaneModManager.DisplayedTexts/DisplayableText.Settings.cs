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
        public const string ThemeFollowPhone = "Follow device";
        public const string ThemeFollowWindows = "Follow Windows";
        public const string ThemeLight = "Light";
        public const string ThemeDark = "Dark";

        public const string CardSize = "Mod card size";
        public const string CardSizeSmall = "Small";
        public const string CardSizeMedium = "Medium";
        public const string CardSizeLarge = "Large";
        public const string CardSizePreviewSubtitle = "Static · 1 file";

        public const string Connections = "Connections";
        public const string ServerAddress = "Mod server address";
        public const string ServerSearching = "Searching…";
        public const string ServerChecking = "Checking connection…";
        public const string ServerNotFound = "Not found";
        public const string ServerVersionMismatch = "Version mismatch · update apps";
        public const string ServerAddressTitle = "Mod server";
        public const string ServerAddressMessage = "Enter the mod server's address, such as 192.168.1.20.\nAdd the port if it is not 36363: 192.168.1.20:6000.\nLeave it empty to search automatically.";
        public const string Connect = "Connect";
        public const string CouldNotConnectTitle = "Could not connect";
        public const string Shizuku = "Shizuku";

        public const string About = "About";
        public const string Credits = "Credits";
        public const string CreditsDetail = "Work of others this app uses";

        /// <summary>
        /// The name of a made-up card in the card size's preview: "Mod #1".
        /// </summary>
        /// <param name="number">The card's place in the row, starting at 1.</param>
        public static string CardSizePreviewName(int number) =>
            $"Mod #{number}";

        /// <summary>
        /// The line under the card size's preview: "2 columns in portrait · 4 in landscape on this device".
        /// </summary>
        /// <param name="uprightColumnCount">The columns of cards the library shows in portrait.</param>
        /// <param name="sidewaysColumnCount">The columns it shows in landscape.</param>
        public static string CardSizeColumns(int uprightColumnCount, int sidewaysColumnCount)
        {
            string upright = uprightColumnCount == 1 ? "1 column" : $"{uprightColumnCount} columns";

            return $"{upright} in portrait · {sidewaysColumnCount} in landscape on this device";
        }

        /// <summary>
        /// The line under "Mod server address" when the app found the server by itself.
        /// </summary>
        /// <param name="address">The server's address, for example "192.168.1.20:36363".</param>
        public static string ServerFoundAutomatically(string address) =>
            $"Found automatically · {address}";

        /// <summary>
        /// The line under "Mod server address" when the server is at the address the user entered.
        /// </summary>
        /// <param name="address">The server's address, for example "192.168.1.20:36363".</param>
        public static string ServerAtEnteredAddress(string address) =>
            $"Entered by hand · {address}";

        /// <summary>
        /// The address row while a typed address is checked: "Connecting to 192.168.1.20:36363…".
        /// </summary>
        /// <param name="address">The address the user entered.</param>
        public static string Connecting(string address) =>
            $"Connecting to {address}…";

        /// <param name="address">The address the user entered.</param>
        public static string CouldNotConnectMessage(string address) =>
            $"Nothing at '{address}' answered like a mod server. Check the address. Check that the mod server is running and that the firewall allows it.";
    }
}
