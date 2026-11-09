namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's export of the mods selected in the library: its dialog, and what it says when the export ends.
    /// </summary>
    public static class Export
    {
        /// <summary>
        /// The selection bar's button that opens the dialog.
        /// </summary>
        public const string Open = "Export";

        public const string ModPackName = "Mod pack name";
        public const string ModPackNamePlaceholder = "Mod pack";
        public const string SaveTo = "Save to";
        public const string Browse = "Browse…";
        public const string WhatIsWritten = "What is written";
        public const string Cancel = Common.Cancel;
        public const string Start = "Export";
        public const string DestinationMissing = "Directory does not exist";
        public const string ExportRunning = "Export still running. Wait for it to finish.";
        public const string NotExportedTitle = "Not exported";
        public const string ExportedTitle = "Exported";
        public const string OpenDirectory = "Open directory";
        public const string Close = Common.Close;

        /// <summary>
        /// The preview in the list of what is written; its extension comes from the mod server.
        /// </summary>
        public const string Preview = "preview";

        /// <summary>
        /// "Export Belfast · Maid", or "Export 3 mods as a mod pack".
        /// </summary>
        public static string Title(int modCount, string firstModName) =>
            modCount == 1 ? $"Export {firstModName}" : $"Export {modCount} mods as a mod pack";

        /// <summary>
        /// The export's directory exists already: "D:\Mods\Belfast · Maid exists already.
        /// Choose another name or place."
        /// </summary>
        public static string DirectoryExists(string exportDirectory) =>
            $"{exportDirectory} exists already. Choose another name or place.";

        /// <summary>
        /// Nothing could be written where the export goes.
        /// </summary>
        public static string DirectoryUnwritable(string destinationDirectory) =>
            $"Nothing could be written in {destinationDirectory}. Choose another place.";

        /// <summary>
        /// "3 mods exported into D:\Mods\Heavy cruisers."
        /// </summary>
        public static string Exported(int count, string exportDirectory) =>
            count == 1 ? $"1 mod exported into {exportDirectory}." : $"{count} mods exported into {exportDirectory}.";

        /// <summary>
        /// The mods the mod server did not send, or not as its catalog says.
        /// </summary>
        public static string NotSent(int count) =>
            count == 1
                ? "1 mod was not exported: the mod server could not be reached, or did not send its files as its catalog says."
                : $"{count} mods were not exported: the mod server could not be reached, or did not send their files as its catalog says.";

        /// <summary>
        /// The mods that could not be written on this device.
        /// </summary>
        public static string NotWritten(int count) =>
            count == 1
                ? "1 mod was not exported: its files could not be written on this device (no space left, or a path too long)."
                : $"{count} mods were not exported: their files could not be written on this device (no space left, or a path too long).";
    }
}
