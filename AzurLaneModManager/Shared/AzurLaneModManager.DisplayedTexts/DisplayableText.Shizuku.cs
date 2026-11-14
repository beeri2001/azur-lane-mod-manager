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
        public const string NotInstalledDetail = "Azur Lane Mod Manager needs this separate app to read and change Azur Lane's files, and to see whether Azur Lane is running.";
        public const string GetShizuku = "Get Shizuku";

        public const string NotRunningStatus = "Shizuku not running";
        public const string NotRunningDetail = "Open Shizuku, tap Start, then come back.";
        public const string OpenShizuku = "Open Shizuku";

        public const string PermissionRequiredStatus = "Permission needed";
        public const string PermissionRequiredDetail = "Azur Lane Mod Manager needs Shizuku's permission to read and change Azur Lane's files, and to check whether Azur Lane is running.";
        public const string GrantPermission = "Allow";

        public const string PermissionDeniedStatus = "Permission denied";
        public const string PermissionDeniedDetail = "Allow Azur Lane Mod Manager in Shizuku's list of authorized apps, then come back.";

        public const string ReadyStatus = "Shizuku ready";
        public const string ReadyDetail = "Shizuku is running, and Azur Lane Mod Manager can use it.";

        // The state in a few words, for where the title already says it is about Shizuku (the home page's card, the settings).
        public const string StateNotInstalled = "Not installed";
        public const string StateNotRunning = "Not running";
        public const string StatePermissionRequired = "Permission needed";
        public const string StatePermissionDenied = "Permission denied";
        public const string StateReady = "Ready";
    }
}
