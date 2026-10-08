namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The details of one mod.
    /// </summary>
    public static class ModDetails
    {
        public const string Title = "Mod details";

        public const string Authors = "Authors";
        public const string Tags = "Tags";
        public const string ReplacedFiles = "Replaces these game files";

        public const string NoDescription = "No description.";
        public const string UnknownAuthors = "Unknown";
        public const string NoTags = "None";

        /// <summary>
        /// The mod's type with its subtype: "skin, static".
        /// </summary>
        /// <param name="category">The mod's type.</param>
        /// <param name="subCategory">The mod's subtype.</param>
        public static string Kind(string category, string subCategory) =>
            $"{category}, {subCategory}";

        /// <param name="conflictNames">The installed mods in the way (<see cref="Common.QuotedNames"/>).</param>
        public static string ReplaceAndInstall(string conflictNames) =>
            $"Replace {conflictNames} and install";
    }
}
