namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's import: choosing what to import, and the review of the mods it proposes.
    /// </summary>
    public static class Import
    {
        public const string Intro = "The app proposes the mods it finds, which can then be reviewed before importing them.";
        public const string DropHere = "Drop directories or files here";
        public const string DropHint = "Mod directories, a directory of mods, or bundles";
        public const string DropCaption = "Import";
        public const string ChooseDirectory = "Choose a directory";
        public const string ChooseFiles = "Choose files";
        public const string NotFound = "Nothing there any more";
        public const string NoShipOrCharacterList = "Ship, skin and character lists are not here yet: the import needs them to tell which files form one skin and which ship or character a mod is for. They come from the mod server once it has fetched them. Online resources under Library maintenance shows what it holds.";

        public const string ReviewTitle = "Review proposed mods";
        public const string NoMods = "No mods found";
        public const string NoCategory = "No type yet";
        public const string PickAMod = "Choose a mod on the left";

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

        // The ship or character picker: the mod's ships and characters as chips, and those found for what is typed.
        public const string SetShip = "Set ship";
        public const string SetCharacter = "Set character";
        public const string AddShipOrCharacter = "Add ship or character";
        public const string RemoveShipOrCharacter = "Remove ship or character";
        public const string NoShipFound = "No ship by that name";
        public const string NoShipOrCharacterFound = "No ship or character by that name";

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
        /// A file whose name or directory says another game path than its bundle, which it gets: "AssetBundles/painting/x · named 'live2d/x' on this device".
        /// </summary>
        /// <param name="path">The game path its bundle gives it.</param>
        /// <param name="sourceDirectoryAndName">The directory it is in and its name, on this device.</param>
        public static string NamedOtherwiseFile(string path, string sourceDirectoryAndName) =>
            $"{path} · named '{sourceDirectoryAndName}' on this device";

        public const string Skin = "Skin";
        public const string LoadingScreen = "Loading screen";
        public const string LoginScreen = "Login screen";
        public const string FactionLoadingScreen = "Faction loading screen";
        public const string CharacterPainting = "Character painting";
        public const string Static = "Static";
        public const string Dynamic = "Dynamic";
        public const string Live2D = "Live2D";

        public const string StateReady = "Ready";
        public const string StateToApprove = "To approve";
        public const string StateInvalid = "To fix";
        public const string StateExcluded = "Left out";

        public const string NotUploadedTitle = "Not imported";
        public const string NotUploadedIntro = "Kept on this device until imported or forgotten. Review them to fix what stopped them, then import them again.";
        public const string ReviewNotUploaded = "Review";
        public const string LastUploadFailed = "Not imported last time";
        public const string Forget = "Forget";
        public const string CheckAgainSource = "Mods not imported";
        public const string NotUploadedNameTaken = "Mod server already has a mod or unfinished upload with this name.";
        public const string NotUploadedFileUnreadable = "A file could not be read.";
        public const string NotUploadedFailed = "Mod server could not be reached, or did not take it.";

        /// <summary>
        /// The review's upload button: "Import 11 mods" (the user imports; that the mods go to the mod server is not theirs to know).
        /// </summary>
        /// <param name="count">The mods that are ready.</param>
        public static string Upload(int count) =>
            count == 1 ? "Import 1 mod" : $"Import {count} mods";

        public const string UploadSpaceShortTitle = "Not enough storage space";

        /// <summary>
        /// The storage space the ready mods need, and the mod server's free space: "Requires 3.4 GB · 120 GB free on mod server".
        /// </summary>
        public static string UploadSpace(long neededBytes, long freeBytes) =>
            $"Requires {ModEditing.Size(neededBytes)} · {ModEditing.Size(freeBytes)} free on mod server";

        /// <summary>
        /// The storage space the ready mods need, when the mod server's free space is not known: "Requires 3.4 GB".
        /// </summary>
        public static string UploadSpaceNeeded(long neededBytes) =>
            $"Requires {ModEditing.Size(neededBytes)}";

        /// <summary>
        /// The ready mods do not fit: "Not enough storage space on mod server: these mods need 3.4 GB, plus 500 MB kept free; its disk has 2.1 GB free".
        /// </summary>
        public static string UploadSpaceShort(long neededBytes, long keptFreeBytes, long freeBytes) =>
            $"Not enough storage space on mod server: these mods need {ModEditing.Size(neededBytes)}, plus {ModEditing.Size(keptFreeBytes)} kept free; its disk has {ModEditing.Size(freeBytes)} free";

        /// <summary>
        /// What the last upload did, on the import's start: "Imported 11 mods" or "Imported 10 of 11 mods".
        /// </summary>
        /// <param name="uploadedCount">The mods now in the mod server's library.</param>
        /// <param name="totalCount">The mods the upload was given.</param>
        public static string Uploaded(int uploadedCount, int totalCount) =>
            uploadedCount == totalCount
                ? (totalCount == 1 ? "Imported 1 mod" : $"Imported {totalCount} mods")
                : $"Imported {uploadedCount} of {totalCount} mods";

        public const string LeaveTitle = "Discard import review?";
        public const string LeaveMessage = "Proposed mods that are not imported yet and changes made to them are lost.";
        public const string LeaveDiscard = ModEditing.LeaveDiscard;
        public const string LeaveKeepReviewing = "Keep reviewing";

        public const string LeftOutTitle = "Left out";
        public const string LeftOutOfMod = "Left out of the mod";
        public const string UnusedFilesKept = "Included in mod directory, kept as additional files but not used";
        public const string UnusedFilesLeftOut = "Included in mod directory, left out";
        public const string KeepUnusedFiles = "Keep with mod";
        public const string LeftOutNotGameFile = "Not one of the mod's game files";
        public const string LeftOutIntro = "Files and directories in none of the proposed mods, and why.";
        public const string LeftOutNotRecognized = "Not recognised";
        public const string LeftOutNotRecognizedHint = "Unknown to the app, or not usable in a mod. Check that nothing needed is among them.";
        public const string LeftOutInvalid = "Not a valid mod";
        public const string LeftOutInvalidHint = "Meant as a mod, but they break a rule, so they are not proposed. Fix them on disk and import again.";
        public const string LeftOutIgnored = "Ignored";
        public const string LeftOutIgnoredHint = "Known not to be part of a mod, and left out on purpose.";

        public const string LeftOutNote = "Note";
        public const string LeftOutArchive = "Archive · its contents are not read";
        public const string LeftOutUnknownFileKind = "Not a bundle, image, note or archive";
        public const string LeftOutNonPrimaryPreview = "Another image is the mod's preview";
        public const string LeftOutImageInGameDirectory = "Image inside a game directory";
        public const string LeftOutEmptyDirectory = "Empty directory";
        public const string LeftOutNoBundles = "Holds no bundles";

        public const string LeftOutNotInMetadataFile = "Not listed in the mod's metadata file";
        public const string LeftOutUnusedInMetadataFile = "Listed in the mod's metadata file as kept but not used";
        public const string LeftOutMetadataFileUnreadable = "Exported mod with an unreadable metadata file";
        public const string LeftOutMetadataFileVersionUnknown = "Exported mod with a metadata file from another version of the app";
        public const string LeftOutMetadataFileFilesMissing = "Exported mod with none of its files present";
        public const string LeftOutNotUnityBundle = "Not a Unity bundle";
        public const string LeftOutDamagedBundle = "Damaged bundle: cannot be read";
        public const string LeftOutUnreadableFile = "Could not be read: may be in use";
        public const string LeftOutPreviewWithoutMod = "Preview of a mod without usable bundles";

        /// <summary>
        /// A file of a kind of mod the manager cannot handle yet.
        /// </summary>
        /// <param name="gamePath">The game path its bundle names.</param>
        public static string LeftOutUnsupportedKind(string gamePath) =>
            $"Kind of mod not supported yet: {gamePath}";

        /// <summary>
        /// A file whose bundle is the same game file as another file of its mod, which the mod keeps.
        /// </summary>
        /// <param name="gamePath">The game path both bundles name.</param>
        public static string LeftOutSameGamePath(string gamePath) =>
            $"Replaces the same game file as another file of the mod: {gamePath}";

        /// <summary>
        /// An exported mod whose metadata file lists its files, or names its preview, wrongly.
        /// </summary>
        /// <param name="path">The game path or preview name it is about, or null.</param>
        public static string LeftOutMetadataFileInvalid(string? path) =>
            path is null ? "Exported mod whose metadata file lists its files wrongly" : $"Exported mod whose metadata file lists its files wrongly: {path}";

        /// <summary>
        /// The title of one kind of what the importer left out: "Not recognized · 2".
        /// </summary>
        /// <param name="kind">The kind, for example <see cref="LeftOutNotRecognized"/>.</param>
        /// <param name="count">How many files and directories are of that kind.</param>
        public static string LeftOutGroupTitle(string kind, int count) =>
            $"{kind} · {count}";

        /// <summary>
        /// The line under the review's "Left out": "5 files and directories".
        /// </summary>
        public static string LeftOutCount(int count) =>
            count == 1 ? "1 file or directory" : $"{count} files and directories";

        public const string UnfinishedTitle = "Unfinished uploads";
        public const string UnfinishedIntro = "Uploads that stopped before finishing. Each keeps its name on the mod server. Discard it, then import its directory again.";
        public const string Drop = "Discard";

        /// <summary>
        /// The line under an unfinished upload's name: "4 of 10 files arrived · last change 18-10-2026 12:30".
        /// </summary>
        /// <param name="arrivedCount">The files that reached the mod server.</param>
        /// <param name="fileCount">The files the upload announced.</param>
        /// <param name="lastChange">When the mod server last received something for it, in local time.</param>
        public static string UnfinishedDetails(int arrivedCount, int fileCount, DateTime lastChange) =>
            $"{arrivedCount} of {Mod.FileCount(fileCount)} arrived · last change {lastChange:g}";

        public const string NotConnected = "Not connected to mod server · names already on it are not checked";
        public const string VersionMismatch = DesktopLibrary.VersionMismatch;
        public const string TakenNamesFailed = "Could not read mod server's names · they are not checked";
        public const string ShipOrCharacterListTooNew = "Ship, character and skin lists can no longer be updated · mods of newer skins are not recognised";

        public const string ProblemNameMissing = "Enter a name.";
        public const string ProblemNameUsedTwice = "Another mod in this import has the same name. Give one of them another name.";
        public const string ProblemNameTaken = "Mod server already has a mod, or an unfinished upload, with this name. Rename this one, or leave it out.";
        public const string ProblemShipMissing = "Choose the ship this skin is for.";
        public const string ProblemMoreThanOneShip = "A skin is for one ship. Keep only one.";
        public const string ProblemFilesOfOtherSkin = "Directory holds files of another skin. Remove them from the directory and import it again.";
        public const string ProblemNotChecked = "Split from a dump, and named after what the bundles say. Rename it if needed.";
        public const string ProblemSplitFromMixedTypeMod = "Split from a mod with more than one kind of file, so the name has the kind added. Rename it if needed.";
        public const string ProblemSkinNameAdded = "Directory had only the ship's name, like another mod's, so the skin's name was added. Rename it if needed.";
        public const string ProblemShipFromBundles = "Metadata file names no ship, so it got the ship the bundles name.";
        public const string ProblemCharacterPainting = "No ship has a skin by this name, so it is taken as a character painting. If it is a newer ship's skin, leave it out and import it again once the ship list has that ship.";
        public const string ChangeNoPreview = "no preview";
        public const string ChangePlacementReset = "preview placement reset to the middle";

        /// <summary>
        /// What a mod with files that cannot be among its game files says: "1 file is not a usable bundle and is left out (see below)."
        /// </summary>
        public static string ProblemFilesLeftOut(int count) =>
            count == 1
                ? "1 file is not a usable bundle and is left out (see below)."
                : $"{count} files are not usable bundles and are left out (see below).";

        /// <summary>
        /// What a mod says that keeps files that cannot be among its game files: "1 file is not a usable bundle.
        /// It is kept with the mod, but not installed (see below)."
        /// </summary>
        public static string ProblemFilesKept(int count) =>
            count == 1
                ? "1 file is not a usable bundle. It is kept with the mod, but not installed (see below)."
                : $"{count} files are not usable bundles. They are kept with the mod, but not installed (see below).";

        /// <summary>
        /// The last line of what a mod to approve says, under its reasons.
        /// </summary>
        public const string ProblemApprove = $"Tick '{Approved}' to import it this way.";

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
        /// Check the files below."
        /// </summary>
        /// <param name="changes">The changes, for example <see cref="ChangeFilesChanged"/> and <see cref="ChangeNoPreview"/>.</param>
        public static string ProblemChangedSinceExport(IReadOnlyList<string> changes) =>
            $"Changes compared to metadata file: {string.Join(", ", changes)}. Check the files below.";

        /// <summary>
        /// The count of mods in one state, on the review's chips: "11 ready".
        /// </summary>
        public static string ReadyCount(int count) =>
            $"{count} ready";

        public static string ToApproveCount(int count) =>
            $"{count} to approve";

        public static string InvalidCount(int count) =>
            $"{count} to fix";

        public static string ExcludedCount(int count) =>
            $"{count} left out";

        public const string SourceDirectoryTitle = "Source directory";
        public const string OpenInExplorer = "Open in Explorer";
        public const string Reimport = "Import again";
        public const string ReimportConfirmTitle = "Import directory again?";
        public const string ReimportAccept = "Import again";
        public const string SourceDirectoryNotOpenedTitle = "Could not open directory";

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
        /// The line in the review's bottom bar: "11 of 14 mods will be imported · 2 to approve · 1 to fix".
        /// </summary>
        /// <param name="readyCount">The mods that are ready.</param>
        /// <param name="includedCount">The mods that are imported (not left out).</param>
        /// <param name="toApproveCount">The mods that only need the user's approval.</param>
        /// <param name="invalidCount">The mods with a problem to fix.</param>
        public static string UploadSummary(int readyCount, int includedCount, int toApproveCount, int invalidCount)
        {
            string summary = includedCount == 1 ? $"{readyCount} of 1 mod will be imported" : $"{readyCount} of {includedCount} mods will be imported";
            if (toApproveCount > 0)
                summary += $" · {ToApproveCount(toApproveCount)}";

            if (invalidCount > 0)
                summary += $" · {InvalidCount(invalidCount)}";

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
        /// While the bundles of what is imported are read, under <see cref="Reading"/>: "Reading bundles: 120 of 480".
        /// </summary>
        public static string ReadingBundles(int readCount, int count) =>
            $"Reading bundles: {readCount} of {count}";

        /// <summary>
        /// In the place of <see cref="ReadingBundles"/>, once Cancel is pressed, until the reading has stopped.
        /// </summary>
        public const string CancellingReading = "Cancelling…";

        /// <summary>
        /// The chosen directory or file could not be read.
        /// </summary>
        /// <param name="path">The chosen directory or file, or <see cref="SeveralItems"/>.</param>
        public static string ReadFailed(string path) =>
            $"Could not read {path}";

        /// <summary>
        /// The line under a proposed mod's name: "Skin, Live2D · 7 files".
        /// </summary>
        /// <param name="kind">The mod's category and subcategory (<see cref="ModDetails.Kind"/>), or <see cref="NoCategory"/>.</param>
        /// <param name="fileCount">The number of game files.</param>
        public static string ProposedModDetails(string kind, int fileCount) =>
            $"{kind} · {Mod.FileCount(fileCount)}";

        /// <summary>
        /// What the review found: "14 mods found · 6 files left out".
        /// </summary>
        /// <param name="modCount">The number of proposed mods.</param>
        /// <param name="issueCount">The number of files and directories that are not part of a proposed mod.</param>
        public static string Found(int modCount, int issueCount)
        {
            string mods = modCount == 1 ? "1 mod found" : $"{modCount} mods found";

            if (issueCount == 0)
                return mods;

            return issueCount == 1 ? $"{mods} · 1 file left out" : $"{mods} · {issueCount} files left out";
        }
    }
}
