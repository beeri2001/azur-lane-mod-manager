namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The names of what the user can do, one nested class per screen, for the commands that do it.
    /// A name is written as a button is ("Save mod details"), so the error log and the failure dialog can say it failed.
    /// </summary>
    public static class Actions
    {
        /// <summary>
        /// Going to a page or a section, from wherever the apps offer it.
        /// </summary>
        public static class Navigation
        {
            public const string OpenSection = "Open section";
            public const string OpenModLibrary = "Open mod library";
            public const string OpenImport = "Open import";
            public const string OpenLibraryMaintenance = "Open library maintenance";
            public const string OpenSettings = "Open settings";
            public const string OpenShizukuForm = "Open Shizuku form";
            public const string OpenCredits = "Open credits";
        }

        public static class Home
        {
            public const string Start = "Open home";
            public const string OpenAzurLane = "Open Azur Lane";
            public const string ClickModServerStatus = "Open mod server status";
            public const string TapModServerStatus = "Open mod server status";
            public const string ClickUpdates = "Open updates";
            public const string SyncLibrary = "Sync library";
        }

        public static class ModLibrary
        {
            public const string Load = "Load mod library";
            public const string ClickMod = "Open mod";
            public const string ToggleModSelection = "Select mod";
            public const string SelectModRange = "Select range of mods";
            public const string SelectMod = "Select mod";
            public const string SelectAllShown = "Select all shown mods";
            public const string ClearSelection = "Clear selection";
            public const string DeleteSelected = "Delete selected mods";
            public const string OpenExportOfSelected = "Export selected mods";
            public const string SearchModServerAgain = "Search mod server again";
        }

        public static class ModList
        {
            public const string Open = "Open mod library";
            public const string OpenModDetails = "Open mod details";
        }

        /// <summary>
        /// Putting mods into the game and taking them out, from the mod list and the mod details.
        /// </summary>
        public static class ModInstall
        {
            public const string InstallOrRemove = "Install or remove mod";
            public const string Remove = "Remove mod";
            public const string ReplaceInstalled = "Replace installed mods";
        }

        /// <summary>
        /// Putting mods in a group and taking them out, and installing a whole group.
        /// </summary>
        public static class ModGroups
        {
            public const string Toggle = "Change favourite";
            public const string ChangeSelected = "Change selected favourites";
            public const string Replace = "Replace favourite";
            public const string CloseNotice = "Close favourites notice";
            public const string Install = "Install favourites";
            public const string Uninstall = "Uninstall favourites";
        }

        public static class ModDetails
        {
            public const string Leave = "Leave mod details";
            public const string ShowGameFiles = "Show game files";
            public const string OpenPreviewEditor = "Open preview editor";
            public const string PastePreview = "Paste preview";
            public const string Save = "Save mod details";
            public const string SaveAsNewMod = "Save as new mod";
            public const string DiscardChanges = "Discard changes";
            public const string Delete = "Delete mod";
            public const string ChooseFilesToAdd = "Choose files to add";
            public const string RemoveFile = "Remove file";
            public const string ChooseUnusedFilesToAdd = "Choose additional files to add";
            public const string RemoveUnusedFile = "Remove additional file";
            public const string ChoosePreview = "Choose preview";
            public const string RemovePreview = "Remove preview";
            public const string ChooseShipOrCharacter = "Choose ship or character";
            public const string RemoveShipOrCharacter = "Remove ship or character";
            public const string ChooseFirstShipOrCharacterFound = "Choose first ship or character found";
            public const string CheckShipAndCharacterLists = "Check mod server's ship and character lists";
            public const string OpenModDirectory = "Open mod directory";
        }

        public static class PreviewEditor
        {
            public const string ShowCardPosition = "Show card position";
            public const string ShowDetailsZoom = "Show details zoom";
            public const string MoveCardPart = "Move preview";
            public const string ZoomWithMouseWheel = "Zoom preview";
            public const string ResetPosition = "Reset position";
            public const string SavePosition = "Save position";
            public const string Leave = "Leave preview editor";
        }

        public static class Export
        {
            public const string ChooseDestination = "Choose export destination";
            public const string Cancel = "Cancel export";
            public const string ExportMods = "Export mods";
        }

        /// <summary>
        /// The import page, with its mods that were not uploaded and its unfinished uploads.
        /// </summary>
        public static class Import
        {
            public const string ImportGameFiles = "Import files from Android";
            public const string DiscardGameFiles = "Discard files from Android";
            public const string ReadGameFiles = "Read files from Android";
            public const string ChooseDirectory = "Choose directory to import";
            public const string ChooseFiles = "Choose files to import";
            public const string CancelReading = "Cancel reading import";
            public const string OpenReview = "Open import review";
            public const string ReadFailedUploads = "Read mods not imported";
            public const string CheckFailedUploadsAgain = "Review mods not imported";
            public const string ForgetFailedUpload = "Forget mod not imported";
            public const string ReadUnfinishedUploads = "Read unfinished uploads";
            public const string DropUnfinishedUpload = "Discard unfinished upload";
        }

        public static class ImportReview
        {
            public const string ShowProposedMod = "Show proposed mod";
            public const string ShowLeftOut = "Show left-out files";
            public const string ReadDiskSpace = "Read mod server's disk space";
            public const string FilterProposedMods = "Filter proposed mods";
            public const string OpenSourceDirectory = "Open source directory";
            public const string ImportDirectoryAgain = "Import directory again";
            public const string MarkToCheckAsChecked = "Mark all as approved";
            public const string Upload = "Import mods";
            public const string Leave = "Leave import review";
            public const string CreateThumbnails = "Create preview thumbnails";
            public const string ShowLargePreview = "Show large preview";
            public const string CloseLargePreview = "Close large preview";
        }

        public static class LibraryMaintenance
        {
            public const string ReadLeftovers = "Read leftover directories";
            public const string ReadStorage = "Read library storage";
            public const string ChangeDiskAlmostFull = "Change when disk is almost full";
            public const string ReadFetchableResources = "Read online resources";
            public const string FetchNow = "Fetch online resources";
            public const string DeleteLeftovers = "Delete leftover directories";
            public const string GoBack = "Leave library maintenance";
        }

        public static class GameFileImport
        {
            public const string Scan = "Scan game files";
            public const string Send = "Send game files to mod server";
            public const string HideCard = "Hide mods found in Azur Lane";
            public const string OfferAgain = "Offer sent files again";
            public const string LoadSentCount = "Count sent files";
        }

        public static class Settings
        {
            public const string Appear = "Show settings";
            public const string ChooseTheme = "Choose theme";
            public const string EnterServerAddress = "Enter mod server address";
            public const string SwitchStartWithWindows = "Switch start with Windows";
            public const string RestartModServer = "Restart mod server";
            public const string ChooseModCardSize = "Choose mod card size";
        }

        public static class Shizuku
        {
            public const string DoAction = "Run Shizuku action";
            public const string Close = "Close Shizuku form";
        }

        public static class Credits
        {
            public const string GoBack = "Leave credits";
            public const string ShowLicence = "Show licence";
            public const string OpenWebsite = "Open website";
        }

        public static class Updates
        {
            public const string OpenPage = "Open update page";
            public const string UpdateApp = "Update app";
            public const string UpdateModServer = "Update mod server";
            public const string CancelUpdate = "Cancel update";
            public const string AcceptUpdateStep = "Continue update";
            public const string DeclineUpdateStep = "Stop update";
            public const string ReportFinishedUpdate = "Show update result";
        }

        public static class Filters
        {
            public const string Open = "Open filter";
            public const string ChooseOption = "Choose filter option";
            public const string ToggleFavourites = "Filter by favourites";
            public const string ClosePopup = "Close filter";
        }

        public static class Progress
        {
            public const string OpenWindow = "Open progress window";
            public const string MinimiseWindow = "Minimise progress window";
        }
    }
}
