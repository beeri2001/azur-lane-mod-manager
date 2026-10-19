namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's editing of a mod on its details page. The fields and the problems are worded as the import
    /// review's (<see cref="Import"/>), whose rules they share.
    /// </summary>
    public static class ModEditing
    {
        public const string Name = Import.Name;
        public const string Category = Import.Category;
        public const string SubCategory = Import.SubCategory;
        public const string AuthorsHint = "Several separated by commas";
        public const string AddTag = "Add a tag";
        public const string AddTagButton = "Add";
        public const string RemoveTag = "Remove the tag";

        public const string ProblemNameMissing = Import.ProblemNameMissing;
        public const string ProblemNameTaken = "The mod server already has another mod, or an unfinished upload, with this name.";
        public const string ProblemCategoryMissing = Import.ProblemCategoryMissing;
        public const string ProblemCategoryUnknown = Import.ProblemCategoryUnknown;
        public const string ProblemSubCategoryMissing = Import.ProblemSubCategoryMissing;
        public const string ProblemSubCategoryUnknown = Import.ProblemSubCategoryUnknown;
        public const string NotConnected = Import.NotConnected;
        public const string TakenNamesFailed = Import.TakenNamesFailed;

        public const string FieldName = "name";
        public const string FieldShip = "ship";
        public const string FieldCategory = "type";
        public const string FieldSubCategory = "how it is animated";
        public const string FieldDescription = "description";
        public const string FieldAuthors = "authors";
        public const string FieldSource = "source";
        public const string FieldTags = "tags";

        public const string Discard = "Discard";
        public const string Save = "Save";
        public const string Saving = "Saving…";

        public const string SaveNotConnected = "Not saved: not connected to the mod server.";
        public const string SaveRefused = "Not saved: the mod server has another mod or an unfinished upload with this name, or the mod is being edited elsewhere.";
        public const string SaveModGone = "Not saved: the mod is no longer in the mod server's library.";
        public const string SaveFailed = "Not saved: the mod server could not be reached, or failed. Try again.";

        public const string LeaveTitle = "Discard the changes?";
        public const string LeaveDiscard = "Discard";
        public const string LeaveKeepEditing = "Keep editing";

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
    }
}
