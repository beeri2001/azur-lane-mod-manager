namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The release's launchers, which start the desktop app and the mod server: their message when that fails.
    /// </summary>
    public static class Launcher
    {
        public const string DesktopAppNotOpenedTitle = "Could not open desktop app";
        public const string ModServerNotStartedTitle = "Could not start mod server";
        public const string DesktopAppMissingDetail = "Desktop app is missing from this directory. Unpack the whole release again.";
        public const string ModServerMissingDetail = "Mod server is missing from this directory. Unpack the whole release again.";
        public const string NotStartedDetail = "Windows could not start it.";
        public const string CommandLineNotValidDetail = "Command line is not valid.";
        public const string DesktopAppNotUpdatedTitle = "Could not update desktop app";
        public const string ModServerNotUpdatedTitle = "Could not update mod server";
        public const string DesktopAppStillRunningDetail = "Desktop app did not close. Close it and update again.";
        public const string ModServerStillRunningDetail = "Mod server did not stop. Stop it and update again.";
        public const string UpdateMissingDetail = "Update is incomplete. Update again.";
        public const string UpdateInProgressDetail = "Update is still being applied. Try again in a moment.";
        public const string NotRolledBackDetail = "Update could not be finished or undone. Restart Windows and try again.";
    }
}
