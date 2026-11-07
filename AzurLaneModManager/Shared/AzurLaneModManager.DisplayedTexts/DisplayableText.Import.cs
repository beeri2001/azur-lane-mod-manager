namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's import: choosing what to import, and the review of the mods it proposes.
    /// </summary>
    public static class Import
    {
        public const string Intro = "The app reads what you give it, proposes the mods it finds, and you check them before anything is uploaded.";
        public const string DropHere = "Drop directories or files here";
        public const string DropHint = "Mods' directories, a directory full of mods, or bundles";
        public const string DropCaption = "Import";
        public const string ChooseDirectory = "Choose a directory";
        public const string ChooseFiles = "Choose files";
        public const string NotFound = "There is nothing at that place any more.";
        public const string NoShipList = "The ship and skin lists are not here yet: the import needs them to tell which files form one skin and which ship a mod is for. They come from the mod server once the app is connected to it.";

        public const string ReviewTitle = "Check the proposed mods";
        public const string NoMods = "No mods were found here.";
        public const string NoCategory = "No category yet";
        public const string PickAMod = "Choose a mod on the left to check it.";

        public const string ImportThisMod = "Import mod";
        public const string PreviewExtracted = "Preview extracted from the game files";

        /// <summary>
        /// While the previews of the mods without one are created from their bundles: "Extracting previews: 3 of 10".
        /// </summary>
        public static string ExtractingPreviews(int createdCount, int count) =>
            $"Extracting previews: {createdCount} of {count}";

        public const string Approved = "Approved";
        public const string MarkAllApproved = "Mark all as approved";
        public const string Name = "Name";
        public const string Files = "Files";

        // The ship picker: the mod's ships as chips, and the ships found for what is typed.
        public const string SetShip = "Set ship";
        public const string AddShip = "Add ship";
        public const string RemoveShip = "Remove the ship";
        public const string NoShipFound = "No ship has that name.";

        /// <summary>
        /// A file of an exported mod that changed since the export: "AssetBundles/painting/x · changed".
        /// </summary>
        public static string ChangedFile(string path) =>
            $"{path} · changed";

        /// <summary>
        /// A file an exported mod's metadata file lists that is not there: "AssetBundles/painting/x · missing".
        /// </summary>
        public static string MissingFile(string path) =>
            $"{path} · missing";

        /// <summary>
        /// A file whose name or directory says another game path than its bundle, which it gets: "AssetBundles/painting/x · named 'live2d/x' on this PC".
        /// </summary>
        /// <param name="path">The game path its bundle gives it.</param>
        /// <param name="sourceDirectoryAndName">The directory it is in and its name, on this PC.</param>
        public static string NamedOtherwiseFile(string path, string sourceDirectoryAndName) =>
            $"{path} · named '{sourceDirectoryAndName}' on this PC";

        public const string Skin = "Skin";
        public const string LoadingScreen = "Loading screen";
        public const string LoginScreen = "Login screen";
        public const string StoryPainting = "Story painting";
        public const string Static = "Static";
        public const string Dynamic = "Dynamic";
        public const string Live2D = "Live2D";

        public const string StateReady = "Ready";
        public const string StateToCheck = "Needs a look";
        public const string StateInvalid = "Cannot be uploaded yet";
        public const string StateExcluded = "Left out";

        public const string NotUploadedTitle = "Not uploaded";
        public const string NotUploadedIntro = "Kept on this PC until they are imported or forgotten. Review them to change what stopped them, then import them once more.";
        public const string ReviewNotUploaded = "Review";
        public const string LastUploadFailed = "Not uploaded last time";
        public const string Forget = "Forget";
        public const string CheckAgainSource = "The mods that were not uploaded";
        public const string NotUploadedNameTaken = "The mod server already has a mod or an unfinished upload with this name.";
        public const string NotUploadedFileUnreadable = "One of its files could not be read.";
        public const string NotUploadedFailed = "The mod server could not be reached, or did not take it.";

        /// <summary>
        /// The review's upload button: "Import 11 mods" (the user imports; that the mods go to the mod server is not theirs to know).
        /// </summary>
        /// <param name="count">The mods that are ready.</param>
        public static string Upload(int count) =>
            count == 1 ? "Import 1 mod" : $"Import {count} mods";

        /// <summary>
        /// What the last upload did, on the import's start: "Uploaded 11 mods." or "Uploaded 10 of 11 mods."
        /// </summary>
        /// <param name="uploadedCount">The mods now in the mod server's library.</param>
        /// <param name="totalCount">The mods the upload was given.</param>
        public static string Uploaded(int uploadedCount, int totalCount) =>
            uploadedCount == totalCount
                ? (totalCount == 1 ? "Uploaded 1 mod." : $"Uploaded {totalCount} mods.")
                : $"Uploaded {uploadedCount} of {totalCount} mods.";

        public const string LeftOutTitle = "Left out by the importer";
        public const string LeftOutOfMod = "Left out of the mod";
        public const string UnusedFilesKept = "Included in mod directory, kept as additional files but not used";
        public const string UnusedFilesLeftOut = "Included in mod directory, left out";
        public const string KeepUnusedFiles = "Keep these files with the mod";
        public const string LeftOutNotGameFile = "Not one of the mod's game files";
        public const string LeftOutIntro = "The files and directories that are in none of the proposed mods, and why.";
        public const string LeftOutNotRecognized = "Not recognized";
        public const string LeftOutNotRecognizedHint = "The importer does not know what these are: check that nothing you need is among them.";
        public const string LeftOutInvalid = "Not a valid mod";
        public const string LeftOutInvalidHint = "Meant as a mod, but they break a rule, so they are not proposed. Fix them on disk and import again.";
        public const string LeftOutIgnored = "Ignored";
        public const string LeftOutIgnoredHint = "Known not to be part of a mod, and left out on purpose.";

        public const string LeftOutNote = "A note";
        public const string LeftOutArchive = "An archive; what is in it is not read";
        public const string LeftOutUnknownFileKind = "Not a bundle, an image, a note or an archive";
        public const string LeftOutNonPrimaryPreview = "Another image is the mod's preview";
        public const string LeftOutImageInGameDirectory = "An image inside a game directory";
        public const string LeftOutEmptyDirectory = "An empty directory";
        public const string LeftOutNoBundles = "Holds no bundles";

        public const string LeftOutNotInMetadataFile = "Not listed in the mod's metadata file";
        public const string LeftOutUnusedInMetadataFile = "Listed in the mod's metadata file as kept but not used";
        public const string LeftOutMetadataFileUnreadable = "An exported mod whose metadata file cannot be read";
        public const string LeftOutMetadataFileVersionUnknown = "An exported mod whose metadata file is from another version of the app";
        public const string LeftOutMetadataFileFilesMissing = "An exported mod none of whose files are there";
        public const string LeftOutNotUnityBundle = "Not a game file (a Unity bundle)";
        public const string LeftOutDamagedBundle = "A damaged game file: its Unity bundle cannot be read";
        public const string LeftOutUnreadableFile = "Could not be read: it may be in use";
        public const string LeftOutPreviewWithoutMod = "The preview of a mod none of whose files are usable game files";

        /// <summary>
        /// A file of a kind of mod the manager cannot handle yet.
        /// </summary>
        /// <param name="gamePath">The game path its bundle names.</param>
        public static string LeftOutUnsupportedKind(string gamePath) =>
            $"The manager does not support that kind of mod yet: {gamePath}";

        /// <summary>
        /// A file whose bundle is the same game file as another file of its mod, which the mod keeps.
        /// </summary>
        /// <param name="gamePath">The game path both bundles name.</param>
        public static string LeftOutSameGamePath(string gamePath) =>
            $"The same game file as another file of the mod: {gamePath}";

        /// <summary>
        /// An exported mod whose metadata file lists its files, or names its preview, wrongly.
        /// </summary>
        /// <param name="path">The game path or preview name it is about, or null.</param>
        public static string LeftOutMetadataFileInvalid(string? path) =>
            path is null ? "An exported mod whose metadata file lists its files wrongly" : $"An exported mod whose metadata file lists its files wrongly: {path}";

        /// <summary>
        /// The title of one kind of what the importer left out: "Not recognized · 2".
        /// </summary>
        /// <param name="kind">The kind, for example <see cref="LeftOutNotRecognized"/>.</param>
        /// <param name="count">How many files and directories are of that kind.</param>
        public static string LeftOutGroupTitle(string kind, int count) =>
            $"{kind} · {count}";

        /// <summary>
        /// The line under the review's "Left out by the importer": "5 files and directories".
        /// </summary>
        public static string LeftOutCount(int count) =>
            count == 1 ? "1 file or directory" : $"{count} files and directories";

        public const string UnfinishedTitle = "Unfinished uploads";
        public const string UnfinishedIntro = "Uploads that stopped before they were finished. Each keeps its name on the mod server; drop it, then import its directory again.";
        public const string Drop = "Drop";

        /// <summary>
        /// The line under an unfinished upload's name: "4 of 10 files arrived · last change 18-10-2026 12:30".
        /// </summary>
        /// <param name="arrivedCount">The files that reached the mod server.</param>
        /// <param name="fileCount">The files the upload announced.</param>
        /// <param name="lastChange">When the mod server last received something for it, in local time.</param>
        public static string UnfinishedDetails(int arrivedCount, int fileCount, DateTime lastChange) =>
            $"{arrivedCount} of {Mod.FileCount(fileCount)} arrived · last change {lastChange:g}";

        public const string NotConnected = "Not connected to the mod server: names already on it are not checked.";
        public const string TakenNamesFailed = "The mod server's names could not be read, so they are not checked.";
        public const string ShipListTooNew = "The ship and skin lists can no longer be updated, so mods of newer skins are not recognized.";

        public const string ProblemNameMissing = "Give the mod a name.";
        public const string ProblemNameUsedTwice = "Another mod in this import has the same name; give one of them another name.";
        public const string ProblemNameTaken = "The mod server already has a mod, or an unfinished upload, with this name. Rename this one, or leave it out.";
        public const string ProblemShipMissing = "Choose the ship this skin is for.";
        public const string ProblemMoreThanOneShip = "A skin is for one ship; keep only one.";
        public const string ProblemFilesOfOtherSkin = "Its directory holds files of another skin. Remove them from the directory and import it again.";
        public const string ProblemNotChecked = "Split from a dump, and named after what its bundles say. Change the name if you like, and tick 'Approved'.";
        public const string ProblemSplitFromMixedTypeMod = "Split from a mod with more than one kind of file, so its name has its kind added. Rename it if you like, and tick 'Approved'.";
        public const string ProblemSkinNameAdded = "Its directory had only the ship's name, like another mod's, so its skin's name was added. Rename it if you like, and tick 'Approved'.";
        public const string ProblemStoryPainting = "No ship has a skin by this name, so it is taken as a story painting: a character that is no ship. Tick 'Approved' if it is one. If it is a skin of a ship newer than the ship list, leave it out and import it again once the ship list has that ship.";
        public const string ChangeNoPreview = "no preview";
        public const string ChangePlacementReset = "the preview's placement reset to the middle";

        /// <summary>
        /// What a mod with files that cannot be among its game files asks: "1 of its files is not a usable game file and is left out (see below).
        /// Tick 'Approved' to upload it without."
        /// </summary>
        public static string ProblemFilesLeftOut(int count) =>
            count == 1
                ? $"1 of its files is not a usable game file and is left out (see below). Tick '{Approved}' to upload it without."
                : $"{count} of its files are not usable game files and are left out (see below). Tick '{Approved}' to upload it without them.";

        /// <summary>
        /// What a mod asks that keeps files that cannot be among its game files: "1 of its files is not a usable game file: it is kept with the mod, but not installed (see
        ///  below).
        /// Tick 'Approved' to upload it so."
        /// </summary>
        public static string ProblemFilesKept(int count) =>
            count == 1
                ? $"1 of its files is not a usable game file: it is kept with the mod, but not installed (see below). Tick '{Approved}' to upload it so."
                : $"{count} of its files are not usable game files: they are kept with the mod, but not installed (see below). Tick '{Approved}' to upload them so.";

        /// <summary>
        /// A change since the export: "1 file changed", "3 files changed".
        /// </summary>
        public static string ChangeFilesChanged(int count) =>
            count == 1 ? "1 file changed" : $"{count} files changed";

        /// <summary>
        /// A change since the export: "1 file missing", "3 files missing".
        /// </summary>
        public static string ChangeFilesMissing(int count) =>
            count == 1 ? "1 file missing" : $"{count} files missing";

        /// <summary>
        /// What an exported mod that changed since the export asks: "Changes compared to metadata file: 1 file changed, no preview.
        /// Verify ...".
        /// </summary>
        /// <param name="changes">The changes, for example <see cref="ChangeFilesChanged"/> and <see cref="ChangeNoPreview"/>.</param>
        public static string ProblemChangedSinceExport(IReadOnlyList<string> changes) =>
            $"Changes compared to metadata file: {string.Join(", ", changes)}.\nVerify mod files below, tick '{Approved}' to upload in the current state.";

        /// <summary>
        /// The count of mods in one state, on the review's chips: "11 ready".
        /// </summary>
        public static string ReadyCount(int count) =>
            $"{count} ready";

        public static string ToCheckCount(int count) =>
            $"{count} to check";

        public static string InvalidCount(int count) =>
            $"{count} invalid";

        public static string ExcludedCount(int count) =>
            $"{count} excluded";

        public const string SourceDirectoryTitle = "Source directory";
        public const string OpenInExplorer = "Open in Explorer";
        public const string Reimport = "Import again";
        public const string ReimportConfirmTitle = "Import this directory again?";
        public const string ReimportAccept = "Reimport";
        public const string SourceDirectoryNotOpenedTitle = "The directory could not be opened";

        /// <summary>
        /// Which directory importing a mod again reads, which can be the one above the mod's own.
        /// </summary>
        public static string ReimportHint(string directory) =>
            $"Reads {directory} again and replaces every mod from it. Changes made to them here are lost.";

        /// <summary>
        /// Every mod importing a directory again removes from the review and every mod it adds, by name.
        /// </summary>
        public static string ReimportConfirmation(string directory, IReadOnlyList<string> removedNames, IReadOnlyList<string> importedNames)
        {
            string removed = string.Join('\n', removedNames.Select(name => $"• {name}"));
            string imported = importedNames.Count == 0 ? "None: it holds no mods any more." : string.Join('\n', importedNames.Select(name => $"• {name}"));

            return $"{directory}\n\nRemoved, with any changes made to them here ({removedNames.Count}):\n{removed}\n\nImported again ({importedNames.Count}):\n{imported}";
        }

        /// <summary>
        /// The line in the review's bottom bar: "11 of 14 mods will be uploaded · 2 need a look · 1 cannot be uploaded yet".
        /// </summary>
        /// <param name="readyCount">The mods that are ready.</param>
        /// <param name="includedCount">The mods that are imported (not left out).</param>
        /// <param name="toCheckCount">The mods that only need the user's check.</param>
        /// <param name="invalidCount">The mods with a problem to fix.</param>
        public static string UploadSummary(int readyCount, int includedCount, int toCheckCount, int invalidCount)
        {
            string summary = includedCount == 1 ? $"{readyCount} of 1 mod will be uploaded" : $"{readyCount} of {includedCount} mods will be uploaded";
            if (toCheckCount > 0)
                summary += toCheckCount == 1 ? " · 1 needs a look" : $" · {toCheckCount} need a look";

            if (invalidCount > 0)
                summary += $" · {invalidCount} cannot be uploaded yet";

            return summary;
        }

        /// <summary>
        /// While the chosen directory or file is read: "Reading D:\Mods\Belfast Maid…".
        /// </summary>
        /// <param name="path">The chosen directory or file, or <see cref="SeveralItems"/>.</param>
        public static string Reading(string path) =>
            $"Reading {path}…";

        /// <summary>
        /// Several chosen directories and files, in place of one's path: "D:\Mods (3 items)", or "3 items" when no directory holds them all.
        /// </summary>
        /// <param name="directory">The directory that holds them all, or null.</param>
        /// <param name="count">How many were chosen.</param>
        public static string SeveralItems(string? directory, int count) =>
            directory is null ? $"{count} items" : $"{directory} ({count} items)";

        /// <summary>
        /// While the bundles of what is imported are read, under <see cref="Reading"/>: "Reading the bundles: 120 of 480".
        /// </summary>
        public static string ReadingBundles(int readCount, int count) =>
            $"Reading the bundles: {readCount} of {count}";

        /// <summary>
        /// In the place of <see cref="ReadingBundles"/>, once Cancel is pressed, until the reading has stopped.
        /// </summary>
        public const string CancellingReading = "Cancelling…";

        /// <summary>
        /// The chosen directory or file could not be read.
        /// </summary>
        /// <param name="path">The chosen directory or file, or <see cref="SeveralItems"/>.</param>
        public static string ReadFailed(string path) =>
            $"{path} could not be read.";

        /// <summary>
        /// The line under a proposed mod's name: "skin, live2d · 7 files".
        /// </summary>
        /// <param name="kind">The mod's category and subcategory (<see cref="ModDetails.Kind"/>), or <see cref="NoCategory"/>.</param>
        /// <param name="fileCount">The number of game files.</param>
        public static string ProposedModDetails(string kind, int fileCount) =>
            $"{kind} · {Mod.FileCount(fileCount)}";

        /// <summary>
        /// What the review found: "14 mods found · 6 left out".
        /// </summary>
        /// <param name="modCount">The number of proposed mods.</param>
        /// <param name="issueCount">The number of files and directories that are not part of a proposed mod.</param>
        public static string Found(int modCount, int issueCount)
        {
            string mods = modCount == 1 ? "1 mod found" : $"{modCount} mods found";

            return issueCount == 0 ? mods : $"{mods} · {issueCount} left out";
        }
    }
}
