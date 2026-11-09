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
            public const string Start = "Start home page";
            public const string OpenAzurLane = "Open Azur Lane";
            public const string ClickModServerStatus = "Click mod server status";
            public const string TapModServerStatus = "Tap mod server status";
            public const string SyncLibrary = "Sync library";
        }

        public static class ModLibrary
        {
            public const string Load = "Load mod library";
            public const string ClickMod = "Click mod";
            public const string ToggleModSelection = "Select or deselect mod";
            public const string SelectModRange = "Select range of mods";
            public const string SelectMod = "Select mod";
            public const string SelectAllShown = "Select all shown mods";
            public const string ClearSelection = "Clear selection";
            public const string StartAddingTag = "Start adding tag";
            public const string AddTagToSelected = "Add tag to selected mods";
            public const string CancelAddingTag = "Cancel adding tag";
            public const string DeleteSelected = "Delete selected mods";
            public const string OpenExportOfSelected = "Export selected mods";
            public const string SearchModServerAgain = "Search mod server again";
        }

        public static class ModList
        {
            public const string Load = "Load mod list";
            public const string CheckInstalledMods = "Check installed mods";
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
            public const string AddTag = "Add tag";
            public const string RemoveTag = "Remove tag";
            public const string ChooseFilesToAdd = "Choose files to add";
            public const string RemoveFile = "Remove file";
            public const string ChooseUnusedFilesToAdd = "Choose unused files to add";
            public const string RemoveUnusedFile = "Remove unused file";
            public const string ChoosePreview = "Choose preview";
            public const string RemovePreview = "Remove preview";
            public const string ChooseShip = "Choose ship";
            public const string RemoveShip = "Remove ship";
            public const string ChooseFirstShipFound = "Choose first ship found";
            public const string CheckShipList = "Check mod server's ship list";
            public const string OpenModDirectory = "Open mod directory";
        }

        public static class PreviewEditor
        {
            public const string ShowCardPosition = "Show card position";
            public const string ShowDetailsZoom = "Show details zoom";
            public const string MoveCardPart = "Move card part";
            public const string ZoomWithMouseWheel = "Zoom with mouse wheel";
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
            public const string ChooseDirectory = "Choose directory to import";
            public const string ChooseFiles = "Choose files to import";
            public const string CancelReading = "Cancel reading import";
            public const string OpenReview = "Open import review";
            public const string ReadFailedUploads = "Read failed uploads";
            public const string CheckFailedUploadsAgain = "Check failed uploads again";
            public const string ForgetFailedUpload = "Forget failed upload";
            public const string ReadUnfinishedUploads = "Read unfinished uploads";
            public const string DropUnfinishedUpload = "Drop unfinished upload";
        }

        public static class ImportReview
        {
            public const string ShowProposedMod = "Show proposed mod";
            public const string ShowLeftOut = "Show left-out files";
            public const string FilterProposedMods = "Filter proposed mods";
            public const string OpenSourceDirectory = "Open source directory";
            public const string ImportDirectoryAgain = "Import directory again";
            public const string MarkToCheckAsChecked = "Mark all as checked";
            public const string Upload = "Upload reviewed mods";
            public const string Leave = "Leave import review";
            public const string CreateThumbnails = "Create preview thumbnails";
        }

        public static class LibraryMaintenance
        {
            public const string ReadLeftovers = "Read leftover directories";
            public const string DeleteLeftovers = "Delete leftover directories";
            public const string GoBack = "Leave library maintenance";
        }

        public static class Settings
        {
            public const string Appear = "Show settings";
            public const string ChooseTheme = "Choose theme";
            public const string EnterServerAddress = "Enter mod server address";
            public const string SwitchStartWithWindows = "Switch start with Windows";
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
        }

        public static class Filters
        {
            public const string Open = "Open filter";
            public const string ChooseOption = "Choose filter option";
            public const string ClosePopup = "Close filter";
        }

        public static class Progress
        {
            public const string OpenWindow = "Open progress window";
            public const string MinimiseWindow = "Minimise progress window";
        }
    }
}
