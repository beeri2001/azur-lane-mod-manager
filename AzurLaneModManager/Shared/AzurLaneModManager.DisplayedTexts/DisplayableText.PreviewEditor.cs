namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The desktop app's preview editor: where a mod's preview sits on its card and on its details page.
    /// </summary>
    public static class PreviewEditor
    {
        /// <summary>
        /// The button on the preview's card of a mod's details page that opens the editor.
        /// </summary>
        public const string Open = "Edit preview";

        /// <summary>
        /// The editor's title: the same as the button that opens it.
        /// </summary>
        public const string Title = Open;
        public const string CardTab = "Card";
        public const string DetailsTab = "Details page";
        public const string Zoom = "Zoom";
        public const string Reset = "Reset";
        public const string Save = ModEditing.Save;
        public const string Saving = ModEditing.Saving;
        public const string CardHint = "Drag to move · scroll to zoom";
        public const string DetailsHint = "Image stays centred · zoom is mostly for landscape";
        public const string Upright = "Portrait · fills page";
        public const string Sideways = "Landscape · band next to cards";
        public const string WholeImage = "Whole image";
        public const string Result = "Result";
        /// <summary>
        /// The shape of each result, in italics under it: the square card, and the details page on a phone of 20:9.
        /// </summary>
        public const string CardShape = "Card";
        public const string PortraitAspect = "9:20";
        public const string LandscapeAspect = "20:9";

        public const string SaveNotConnected = ModEditing.SaveNotConnected;
        public const string SaveRefused = "Not saved · mod is being edited elsewhere";
        public const string SaveModGone = ModEditing.SaveModGone;
        public const string SaveFailed = ModEditing.SaveFailed;

        public const string LeaveTitle = "Discard new position?";
        public const string LeaveMessage = "The new preview position is not saved.";
        public const string LeaveDiscard = ModEditing.LeaveDiscard;
        public const string LeaveKeepEditing = ModEditing.LeaveKeepEditing;

        /// <summary>
        /// "1.4×" or "1.25×": a zoom, to the hundredth it is kept to.
        /// </summary>
        public static string ZoomValue(double zoom) =>
            $"{zoom:0.0#}×";
    }
}
