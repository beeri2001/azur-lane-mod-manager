namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The update check, in both apps: the desktop app's home card and settings row, and the phone's settings row and mod server card.
    /// A state and one line each.
    /// </summary>
    public static class Updates
    {
        public const string Title = "Updates";
        public const string NotChecked = "Not checked yet";
        public const string NotCheckedHint = "Waiting for mod server";
        public const string Checking = "Checking…";
        public const string CheckingHint = "Asking mod server";
        public const string UpToDate = "Up to date";
        public const string NoRelease = "No release yet";
        public const string NoReleaseHint = "Nothing to update to";
        public const string CouldNotCheck = "Check failed";
        public const string CouldNotCheckHint = "Mod server or GitHub not reachable";
        public const string NotComparable = "Not a release build";
        public const string NotComparableHint = "Cannot compare this build";
        public const string ModServerOutdated = "Mod server outdated";
        public const string DetailSeparator = " · ";
        public const string OpenRelease = "Click to view release";
        public const string TapToOpenRelease = "Tap to view release";
        public const string ApiCardUpdateRecommended = "Update recommended";

        // The mod server could not read the ship list it fetched last, as a hint on the update and mod server cards, and on its own row in the settings.
        public const string ShipOrCharacterListTooNew = "Cannot update ship, character and skin lists";
        public const string ShipOrCharacterListTitle = "Ship, character and skin lists";
        public const string ShipOrCharacterListTooNewWithUpdate = "They can no longer be updated, so importing and editing may not recognize newer skins. Update the apps.";
        public const string ShipOrCharacterListTooNewWithoutUpdate = "This version can no longer update them. Importing and editing may not recognize newer skins.";

        /// <summary>
        /// A newer release is available: "Update to v1.2 recommended".
        /// </summary>
        public static string UpdateRecommended(string releaseName) =>
            $"Update to {releaseName} recommended";

        /// <summary>
        /// The release this build is: "Latest: v1.2".
        /// </summary>
        public static string Latest(string releaseName) =>
            $"Latest: {releaseName}";
    }
}
