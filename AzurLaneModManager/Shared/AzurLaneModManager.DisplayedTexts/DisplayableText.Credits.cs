namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The credits page: the works of others the app uses, with their licences.
    /// </summary>
    public static class Credits
    {
        public const string Title = "Credits";
        public const string Introduction = "Azur Lane Mod Manager is built with the work of others. Thank you!";
        public const string UseIcons = "Icons";
        public const string UseGameFileAccess = "Access to the game's files";
        public const string Website = "Website";

        /// <summary>
        /// The line under a credit's name: "Icons · version 1.53.0".
        /// </summary>
        /// <param name="use">What the app uses the work for.</param>
        /// <param name="version">The work's version.</param>
        public static string UseAndVersion(string use, string version) =>
            $"{use} · version {version}";

        /// <summary>
        /// The row that shows the licence's full text: "Licence · MIT".
        /// </summary>
        /// <param name="licenceName">The licence's short name, for example "MIT".</param>
        public static string Licence(string licenceName) =>
            $"Licence · {licenceName}";
    }
}
