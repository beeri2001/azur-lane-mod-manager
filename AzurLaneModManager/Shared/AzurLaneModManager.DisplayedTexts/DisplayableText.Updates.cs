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
        public const string NotCheckedHint = "Waits for the mod server";
        public const string Checking = "Checking…";
        public const string CheckingHint = "Asking the mod server";
        public const string UpToDate = "Up to date";
        public const string NoRelease = "No release yet";
        public const string NoReleaseHint = "Nothing to update to";
        public const string CouldNotCheck = "Not checked";
        public const string CouldNotCheckHint = "Could not reach GitHub";
        public const string NotComparable = "Not a release build";
        public const string NotComparableHint = "Cannot compare this build";
        public const string ModServerOutdated = "Mod server is outdated";
        public const string DetailSeparator = " · ";
        public const string OpenRelease = "Click to open its page";
        public const string TapToOpenRelease = "Tap to open its page";
        public const string ApiCardNewVersion = "Newer version available";
        public const string SkipVersion = "Skip this version";

        /// <summary>
        /// The user skipped a newer release: "v1.2 skipped".
        /// </summary>
        public static string Skipped(string releaseName) =>
            $"{releaseName} skipped";

        /// <summary>
        /// What skipping a release does: "No notice for v1.2; a later release shows again".
        /// </summary>
        public static string SkipVersionHint(string releaseName) =>
            $"No notice for {releaseName}; a later release shows again";

        /// <summary>
        /// A newer release is available: "v1.2 available".
        /// </summary>
        public static string NewerVersion(string releaseName) =>
            $"{releaseName} available";

        /// <summary>
        /// The release this build is: "Latest: v1.2".
        /// </summary>
        public static string Latest(string releaseName) =>
            $"Latest: {releaseName}";
    }
}
