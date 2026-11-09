namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's editing of a mod on its details page.
    /// The fields and the problems are worded as the import review's (<see cref="Import"/>), whose rules they share.
    /// </summary>
    public static class ModEditing
    {
        public const string Name = Import.Name;
        public const string AuthorsHint = "Several separated by commas";
        public const string AddTag = "Add a tag";
        public const string AddTagButton = "Add";
        public const string RemoveTag = "Remove the tag";

        public const string ProblemNameMissing = Import.ProblemNameMissing;
        public const string ProblemNameTaken = "The mod server already has another mod, or an unfinished upload, with this name.";
        public const string ProblemShipMissing = Import.ProblemShipMissing;
        public const string ProblemMoreThanOneShip = Import.ProblemMoreThanOneShip;
        public const string ProblemFilesMissing = "A mod needs at least one game file.";
        public const string NotConnected = Import.NotConnected;
        public const string TakenNamesFailed = Import.TakenNamesFailed;

        // The game files: each can be removed, and files are added below them; an added file with a game path the mod has replaces that file.
        public const string FileAdded = "New";
        public const string FileReplaced = "Replaced";
        public const string RemoveFile = "Remove the file";
        public const string SizeUnknown = "size unknown";
        public const string DropFilesHint = "Drop files or a mod's directory here to add them";
        public const string ChooseFiles = "Choose files";
        public const string UnusedFilesHint = "Files kept with the mod but never installed: notes, other images, archives. Drop files here to add them";
        public const string UnusedFilesDropHint = "Drop additional files here";
        public const string DropAddCaption = "Add to the mod";
        public const string FilesNotAddedTitle = "Not added";
        public const string FilesNotAdded = "What was dropped or chosen could not be read.";
        public const string FileNotBundle = "Not a game file (a Unity bundle): remove it";
        public const string FileDamaged = "A damaged game file: its Unity bundle cannot be read; remove it";
        public const string FileUnreadable = "Could not be read: it may be in use or gone; remove it and add it again";
        public const string FileOtherKind = "A game file of another type than this mod's: a mod holds one type; remove it";
        public const string FileUnsupportedKind = "The manager does not support this kind of mod yet: remove it";
        public const string ProblemUnusableFiles = "A file is not a usable game file: remove it to save.";

        /// <summary>
        /// "Named 'Downloads\renamed_icon' on this PC, but the bundle is shipyardicon/duyisibao": a file whose name or directory says another game path than its bundle,
        ///  which it gets.
        /// </summary>
        public static string NamedOtherwise(string sourceDirectoryAndName, string gamePath) =>
            $"Named '{sourceDirectoryAndName}' on this PC, but the bundle is {gamePath}";

        // The mod's directory in the mod server's library, when the mod server runs on this PC.
        public const string OpenInExplorer = Import.OpenInExplorer;
        public const string ModDirectoryNotOpenedTitle = Import.SourceDirectoryNotOpenedTitle;
        public const string ModDirectoryNotOpened = "The mod server could not say where the mod's directory is, or it is not there.";

        // The preview: replaced (chosen, dropped on its card or pasted) or removed.
        public const string PreviewTitle = "Preview";
        public const string PreviewKept = "The mod server's image.";
        public const string PreviewNone = "No preview.";
        public const string PreviewRemoved = "Removed when the changes are saved.";
        public const string PreviewPasted = "From the clipboard.";
        public const string ReplacePreview = "Choose file";
        public const string PastePreview = "Paste clipboard";
        public const string PreviewNotPasted = "The clipboard's image could not be read.";
        public const string RemovePreview = "Remove";
        public const string DropPreviewHint = "Drop an image here to replace it";
        public const string DropPreviewCaption = "Use as the preview";
        public const string PreviewNotUsedTitle = "Not used as the preview";
        public const string PreviewNotAnImage = "The file could not be read as an image.";

        public const string FieldName = "name";
        public const string FieldShips = "ships";
        public const string FieldCategory = "type";
        public const string FieldSubCategory = "how it is animated";
        public const string FieldDescription = "description";
        public const string FieldAuthors = "authors";
        public const string FieldSource = "source";
        public const string FieldTags = "tags";
        public const string FieldFiles = "game files";
        public const string FieldPreview = "preview";
        public const string FieldUnusedFiles = "unused files";

        public const string Discard = "Discard";
        public const string Save = "Save";
        public const string Saving = "Saving";

        public const string SaveNotConnected = "Not saved: not connected to the mod server.";
        public const string SaveRefused = "Not saved: the mod server has another mod or an unfinished upload with this name, or the mod is being edited elsewhere.";
        public const string SaveModGone = "Not saved: the mod is no longer in the mod server's library.";
        public const string SaveFailed = "Not saved: the mod server could not be reached, or failed. Try again.";
        public const string SaveFileUnreadable = "Not saved: a file to send could not be read on this PC. It may have been moved, deleted or in use.";

        public const string SaveAsNew = "Save as new mod";
        public const string SaveAsNewNeedsName = "To save as a new mod, give it a name of its own.";
        public const string SaveAsNewRefused = "Not saved as a new mod: the mod server has another mod or an unfinished upload with this name, or could not copy the mod's files.";
        public const string SaveAsNewCopyLeft = "Not saved as a new mod: a copy with only the new name is left in the library, and could not be deleted.";

        public const string LeaveTitle = "Discard the changes?";
        public const string LeaveDiscard = "Discard";
        public const string LeaveKeepEditing = "Keep editing";

        public const string DeleteTitle = "Delete this mod?";
        public const string Delete = "Delete";
        public const string DeleteMod = "Delete mod";
        public const string DeleteCancel = "Keep it";
        public const string NotDeletedTitle = "Not deleted";
        public const string DeleteNotConnected = "Not connected to the mod server.";
        public const string DeleteInUse = "A file of the mod is in use, perhaps by a phone downloading it. Try again in a moment.";
        public const string DeleteFailed = "The mod server could not be reached, or failed. Try again.";

        /// <summary>
        /// "1.4 MB", "820 KB" or "512 bytes": a file's size.
        /// </summary>
        public static string Size(long byteCount) =>
            byteCount switch
            {
                >= 1024 * 1024 => $"{byteCount / (1024.0 * 1024.0):0.#} MB",
                >= 1024 => $"{byteCount / 1024.0:0} KB",
                _ => $"{byteCount} bytes"
            };

        /// <summary>
        /// "1.4 MB → 1.6 MB": the size of a replaced file, then of the file replacing it.
        /// </summary>
        public static string SizeChange(string oldSize, string newSize) =>
            $"{oldSize} → {newSize}";

        /// <summary>
        /// "From D:\Mods\Belfast\live2d\beierfasite_2": where a replaced or added file, or a new preview, comes from.
        /// </summary>
        public static string From(string sourcePath) =>
            $"From {sourcePath}";

        /// <summary>
        /// "Unsaved changes: description, tags".
        /// </summary>
        public static string Changes(IReadOnlyList<string> fieldNames) =>
            $"Unsaved changes: {string.Join(", ", fieldNames)}";

        /// <summary>
        /// "The changes to the description and tags are not saved."
        /// </summary>
        public static string LeaveMessage(IReadOnlyList<string> fieldNames) =>
            fieldNames.Count == 1
                ? $"The change to the {fieldNames[0]} is not saved."
                : $"The changes to the {string.Join(", ", fieldNames.Take(fieldNames.Count - 1))} and {fieldNames[^1]} are not saved.";

        /// <summary>
        /// "\"Belfast Live2D\" and its files are deleted from the mod server, …": what deleting a mod does, asked first.
        /// </summary>
        public static string DeleteMessage(string modName) =>
            $"\"{modName}\" and its files are deleted from the mod server, and from phones when they sync next. This cannot be undone.";
    }
}
