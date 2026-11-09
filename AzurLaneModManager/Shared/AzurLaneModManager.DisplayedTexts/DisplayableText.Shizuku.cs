namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The Shizuku form: per state of the connection, its status, the explanation under it and the action button.
    /// Also the short name of each state, for the other pages that show it.
    /// </summary>
    public static class Shizuku
    {
        public const string Title = "Shizuku";

        public const string NotInstalledStatus = "Shizuku not installed";
        public const string NotInstalledDetail = "Needed to read and change game files.";
        public const string GetShizuku = "Get Shizuku";

        public const string NotRunningStatus = "Shizuku not running";
        public const string NotRunningDetail = "Open Shizuku, tap Start, then come back.";
        public const string OpenShizuku = "Open Shizuku";

        public const string PermissionRequiredStatus = "Permission needed";
        public const string PermissionRequiredDetail = "Allow this app in Shizuku to read and change game files.";
        public const string GrantPermission = "Grant permission";

        public const string PermissionDeniedStatus = "Permission denied";
        public const string PermissionDeniedDetail = "Allow this app in Shizuku's authorized apps, then come back.";

        public const string ReadyStatus = "Shizuku ready";
        public const string ReadyDetail = "Game files are writable.";

        // The state in a few words, for where the title already says it is about Shizuku (the home page's card, the settings).
        public const string StateNotInstalled = "Not installed";
        public const string StateNotRunning = "Not running";
        public const string StatePermissionRequired = "Permission needed";
        public const string StatePermissionDenied = "Permission denied";
        public const string StateReady = "Ready";
    }
}
