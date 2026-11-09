namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The names of what the user can do, one nested class per screen, for the commands that do it.
    /// A name reads as the start of a sentence ("Saving the mod's details"), so the error log and the failure dialog can say it failed.
    /// </summary>
    public static class Actions
    {
        /// <summary>
        /// Going to a page or a section, from wherever the apps offer it.
        /// </summary>
        public static class Navigation
        {
            public const string OpenSection = "Opening a section";
            public const string OpenModLibrary = "Opening the mod library";
            public const string OpenImport = "Opening the import";
            public const string OpenLibraryMaintenance = "Opening the library maintenance";
            public const string OpenSettings = "Opening the settings";
            public const string OpenShizukuForm = "Opening the Shizuku form";
            public const string OpenCredits = "Opening the credits";
        }

        public static class Home
        {
            public const string Start = "Starting the home page";
            public const string OpenAzurLane = "Opening Azur Lane";
            public const string ClickModServerStatus = "Clicking the mod server's status";
            public const string TapModServerStatus = "Tapping the mod server's status";
            public const string SyncLibrary = "Syncing the library";
        }

        public static class ModLibrary
        {
            public const string Load = "Loading the mod library";
            public const string ClickMod = "Clicking a mod";
            public const string ToggleModSelection = "Selecting or deselecting a mod";
            public const string SelectModRange = "Selecting a range of mods";
            public const string SelectMod = "Selecting a mod";
            public const string SelectAllShown = "Selecting every mod shown";
            public const string ClearSelection = "Clearing the selected mods";
            public const string StartAddingTag = "Starting to add a tag to the selected mods";
            public const string AddTagToSelected = "Adding a tag to the selected mods";
            public const string CancelAddingTag = "Cancelling adding a tag";
            public const string DeleteSelected = "Deleting the selected mods";
            public const string OpenExportOfSelected = "Opening the export of the selected mods";
            public const string SearchModServerAgain = "Searching for the mod server again";
        }

        public static class ModList
        {
            public const string Load = "Loading the mod list";
            public const string CheckInstalledMods = "Checking the installed mods";
            public const string OpenModDetails = "Opening the mod details";
        }

        /// <summary>
        /// Putting mods into the game and taking them out, from the mod list and the mod details.
        /// </summary>
        public static class ModInstall
        {
            public const string InstallOrRemove = "Installing or removing a mod";
            public const string Remove = "Removing a mod";
            public const string ReplaceInstalled = "Replacing installed mods";
        }

        public static class ModDetails
        {
            public const string Leave = "Leaving the mod details";
            public const string ShowGameFiles = "Showing the game files";
            public const string OpenPreviewEditor = "Opening the preview editor";
            public const string PastePreview = "Pasting a mod's preview from the clipboard";
            public const string Save = "Saving the mod's details";
            public const string SaveAsNewMod = "Saving the mod's details as a new mod";
            public const string DiscardChanges = "Discarding the changes to a mod";
            public const string Delete = "Deleting a mod";
            public const string AddTag = "Adding a tag";
            public const string RemoveTag = "Removing a tag";
            public const string ChooseFilesToAdd = "Choosing files to add to a mod";
            public const string RemoveFile = "Removing a mod's file";
            public const string ChooseUnusedFilesToAdd = "Choosing unused files to add to a mod";
            public const string RemoveUnusedFile = "Removing a mod's unused file";
            public const string ChoosePreview = "Choosing a mod's preview";
            public const string RemovePreview = "Removing a mod's preview";
            public const string ChooseShip = "Choosing a mod's ship";
            public const string RemoveShip = "Removing a mod's ship";
            public const string ChooseFirstShipFound = "Choosing the first ship found";
            public const string CheckShipList = "Checking whether the mod server has another ship list";
            public const string OpenModDirectory = "Opening a mod's directory";
        }

        public static class PreviewEditor
        {
            public const string ShowCardPosition = "Showing the card's preview position";
            public const string ShowDetailsZoom = "Showing the details page's preview zoom";
            public const string MoveCardPart = "Moving the card's part of a preview";
            public const string ZoomWithMouseWheel = "Zooming a preview with the mouse wheel";
            public const string ResetPosition = "Resetting a preview's position";
            public const string SavePosition = "Saving a preview's position";
            public const string Leave = "Leaving the preview editor";
        }

        public static class Export
        {
            public const string ChooseDestination = "Choosing where to export to";
            public const string Cancel = "Cancelling an export";
            public const string ExportMods = "Exporting mods";
        }

        /// <summary>
        /// The import page, with its mods that were not uploaded and its unfinished uploads.
        /// </summary>
        public static class Import
        {
            public const string ChooseDirectory = "Choosing a directory to import";
            public const string ChooseFiles = "Choosing files to import";
            public const string CancelReading = "Cancelling the reading of an import";
            public const string OpenReview = "Opening the import review";
            public const string ReadFailedUploads = "Reading the mods that were not uploaded";
            public const string CheckFailedUploadsAgain = "Checking the mods that were not uploaded again";
            public const string ForgetFailedUpload = "Forgetting a mod that was not uploaded";
            public const string ReadUnfinishedUploads = "Reading the unfinished uploads";
            public const string DropUnfinishedUpload = "Dropping an unfinished upload";
        }

        public static class ImportReview
        {
            public const string ShowProposedMod = "Showing a proposed mod";
            public const string ShowLeftOut = "Showing what the importer left out";
            public const string FilterProposedMods = "Filtering the proposed mods";
            public const string OpenSourceDirectory = "Opening a mod's source directory";
            public const string ImportDirectoryAgain = "Importing a mod's directory again";
            public const string MarkToCheckAsChecked = "Marking the mods to check as checked";
            public const string Upload = "Uploading the reviewed mods";
            public const string Leave = "Leaving the import review";
            public const string CreateThumbnails = "Creating the previews' small pictures";
        }

        public static class LibraryMaintenance
        {
            public const string ReadLeftovers = "Reading the leftover directories";
            public const string DeleteLeftovers = "Deleting the leftover directories";
            public const string GoBack = "Going back from the library maintenance";
        }

        public static class Settings
        {
            public const string Appear = "Showing the settings";
            public const string ChooseTheme = "Choosing the theme";
            public const string EnterServerAddress = "Entering the server address";
            public const string SwitchStartWithWindows = "Switching starting with Windows";
            public const string ChooseModCardSize = "Choosing the mod card size";
        }

        public static class Shizuku
        {
            public const string DoAction = "Doing the Shizuku action";
            public const string Close = "Closing the Shizuku form";
        }

        public static class Credits
        {
            public const string GoBack = "Going back from the credits";
            public const string ShowLicence = "Showing a licence";
            public const string OpenWebsite = "Opening a credited work's website";
        }

        public static class Updates
        {
            public const string OpenPage = "Opening the update's page";
        }

        public static class Filters
        {
            public const string Open = "Opening a filter";
            public const string ChooseOption = "Choosing a filter option";
            public const string ClosePopup = "Closing the filter popup";
        }

        public static class Progress
        {
            public const string OpenWindow = "Opening the progress window";
            public const string MinimiseWindow = "Minimising the progress window";
        }
    }
}
