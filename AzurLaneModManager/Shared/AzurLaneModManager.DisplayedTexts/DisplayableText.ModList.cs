namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The mod library: the search box, the filters, what shows instead of an empty list, and the problems that stop an
    /// install from the list.
    /// </summary>
    public static class ModList
    {
        public const string Title = "Mod library";
        public const string SearchPlaceholder = "Search mods";

        public const string StateFilter = "State";
        public const string TypeFilter = "Type";
        public const string SubTypeFilter = "Subtype";
        public const string AllStates = "All states";
        public const string AllTypes = "All types";
        public const string AllSubTypes = "All subtypes";

        public const string NoMods = "No mods in the library yet.";
        public const string NoMatches = "No mods match the filters.";
        public const string Loading = "Loading mods...";
        public const string LoadFailed = "The mod library could not be read.";

        public const string NotFullySyncedProblem = "This mod is not completely on this phone yet. Sync the library, then try again.";

        /// <param name="modCount">All mods in the library.</param>
        public static string ModCount(int modCount) =>
            $"{modCount} mods";

        /// <param name="matchCount">The mods that match the search and the filters.</param>
        /// <param name="modCount">All mods in the library.</param>
        public static string MatchCount(int matchCount, int modCount) =>
            $"{matchCount} of {modCount} mods";

        /// <param name="modName">The mod the user wants to install.</param>
        /// <param name="conflictNames">The installed mods in the way (<see cref="Common.QuotedNames"/>).</param>
        /// <param name="conflictCount">How many installed mods are in the way.</param>
        public static string ConflictProblem(string modName, string conflictNames, int conflictCount) =>
            $"'{modName}' replaces the same game files as {conflictNames}. Installing it will uninstall {(conflictCount == 1 ? "that mod" : "those mods")}.";
    }
}
