namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The question before the desktop app closes while something would be lost.
    /// </summary>
    public static class Close
    {
        public const string Title = "Close app?";
        public const string Accept = "Close";

        public const string ModDetailsNotSaved = "Changes to mod details are not saved.";
        public const string ReviewLost = "Unfinished import review is lost.";
        public const string ImportStillRunning = "Import still running. Remaining mods are not imported.";
    }
}
