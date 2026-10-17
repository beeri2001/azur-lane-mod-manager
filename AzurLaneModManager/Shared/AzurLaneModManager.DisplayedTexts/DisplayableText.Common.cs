namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// Texts that more than one screen shows, in both apps.
    /// </summary>
    public static class Common
    {
        public const string AppName = "Azur Lane Mod Manager";
        public const string Ok = "OK";
        public const string Cancel = "Cancel";
        public const string Close = "Close";
        public const string Back = "Back";

        /// <summary>
        /// Names in quotes, separated by commas: 'Amagi', 'Unzen'.
        /// </summary>
        /// <param name="names">The names, in the order they are shown.</param>
        public static string QuotedNames(IEnumerable<string> names) =>
            string.Join(", ", names.Select(name => $"'{name}'"));
    }
}
