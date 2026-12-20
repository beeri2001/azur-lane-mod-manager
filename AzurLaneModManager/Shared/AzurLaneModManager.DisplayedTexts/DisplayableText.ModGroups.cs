namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// Putting mods in a group and taking them out (the favourites), the group's filter, and installing a whole group.
    /// The group's name comes from the mod server, so every text that names a group gets it, except <see cref="NoFavourites"/>.
    /// </summary>
    public static class ModGroups
    {
        // So many names still read well in one line; more are counted.
        private const int MaximumNamedMods = 3;

        public const string Cancel = "Cancel";
        public const string Close = "Close";
        public const string Replace = "Replace";

        public const string ClashTitle = "Not added · same game files";
        public const string NotConnectedTitle = "Not changed · not connected to mod server";
        public const string GoneTitle = "Not changed · no longer on mod server";
        public const string FailedTitle = "Mod server could not be reached, or failed";

        public const string NotSavedYet = "Not saved yet · same game files";

        /// <summary>The home page's line while the favourites have no mods.</summary>
        public const string NoFavourites = "No favourites yet";

        public const string Install = "Install";
        public const string Uninstall = "Uninstall";
        public const string Installing = "Installing…";
        public const string Uninstalling = "Uninstalling…";

        /// <summary>The group's filter: "Favourites · 12".</summary>
        public static string Filter(string groupName, int modCount) =>
            $"{groupName} · {modCount}";

        public static string Add(string groupName) =>
            $"Add to {groupName}";

        public static string Remove(string groupName) =>
            $"Remove from {groupName}";

        public static string OverlapTitle(string groupName) =>
            $"Same game files as another mod in {groupName}";

        /// <param name="groupName">The group's name.</param>
        /// <param name="addedNames">The mods to add.</param>
        /// <param name="removedNames">The mods that leave the group for them.</param>
        public static string Overlap(string groupName, IReadOnlyList<string> addedNames, IReadOnlyList<string> removedNames) =>
            $"Adding {NameMods(addedNames)} removes {NameMods(removedNames)} from {groupName}.";

        /// <param name="groupName">The group's name.</param>
        /// <param name="clashingNames">The chosen mods that change the same game files as each other.</param>
        public static string Clash(string groupName, IReadOnlyList<string> clashingNames) =>
            $"{NameMods(clashingNames)} change the same game files, so they cannot all be in {groupName}. Select only one of them.";

        public static string NotConnected(string groupName) =>
            $"{groupName} can only be changed while the mod server is connected.";

        /// <summary>The change may have been made all the same, so it does not say that nothing changed.</summary>
        public static string Failed(string groupName) =>
            $"{groupName} may not be up to date. Check mod server, then try again.";

        public static string Gone(IReadOnlyList<string> names, string groupName) =>
            $"{NameMods(names)} or {groupName} was deleted on the mod server.";

        /// <summary>One part of what saving an edit does, after <see cref="NotSavedYet"/>.</summary>
        /// <param name="groupName">The group's name.</param>
        /// <param name="names">The mods that leave the group when the edit is saved.</param>
        public static string SavingRemoves(string groupName, IReadOnlyList<string> names) =>
            $"saving removes {NameMods(names)} from {groupName}";

        /// <summary>The home page's line: "9 of 12 installed".</summary>
        public static string InstalledCount(int installedCount, int modCount) =>
            $"{installedCount} of {modCount} installed";

        public static string Skipped(IReadOnlyList<string> names) =>
            $"Skipped {NameMods(names)}: would overwrite modded game files that are not in the library.";

        public static string NotFullySynced(IReadOnlyList<string> names) =>
            $"Skipped {NameMods(names)}: not fully on this device yet. Sync the library, then try again.";

        public static string InstallFailed(IReadOnlyList<string> names) =>
            $"Could not install {NameMods(names)}. Open the mod to try again.";

        public static string UninstallFailed(IReadOnlyList<string> names) =>
            $"Could not uninstall {NameMods(names)}. Open the mod to try again.";

        // "'A', 'B' and 2 more", or every name when there are few.
        private static string NameMods(IReadOnlyList<string> names) =>
            names.Count <= MaximumNamedMods
                ? Common.QuotedNames(names)
                : $"{Common.QuotedNames(names.Take(MaximumNamedMods))} and {names.Count - MaximumNamedMods} more";
    }
}
