namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The Shizuku form: per state of the connection, its status, the explanation under it and the action button.
    /// </summary>
    public static class Shizuku
    {
        public const string Title = "Shizuku";

        public const string NotInstalledStatus = "Shizuku is not installed";
        public const string NotInstalledDetail = "This app needs Shizuku to read and change the game's files.";
        public const string GetShizuku = "Get Shizuku";

        public const string NotRunningStatus = "Shizuku is not running";
        public const string NotRunningDetail = "Open Shizuku and tap Start, then come back here.";
        public const string OpenShizuku = "Open Shizuku";

        public const string PermissionRequiredStatus = "Permission needed";
        public const string PermissionRequiredDetail = "Allow this app in Shizuku so it can read and change the game's files.";
        public const string GrantPermission = "Grant permission";

        public const string PermissionDeniedStatus = "Permission denied";
        public const string PermissionDeniedDetail = "Allow this app in Shizuku's list of authorized apps, then come back here.";

        public const string ReadyStatus = "Shizuku is ready";
        public const string ReadyDetail = "This app can access the game's files.";
    }
}
