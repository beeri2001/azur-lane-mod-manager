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
    }
}
