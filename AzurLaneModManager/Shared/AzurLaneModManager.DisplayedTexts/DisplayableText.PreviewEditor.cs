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
        public const string Open = "Change preview display";

        public const string Title = "Preview position";
        public const string CardTab = "Card";
        public const string DetailsTab = "Details page";
        public const string Zoom = "Zoom";
        public const string Reset = "Reset";
        public const string Save = ModEditing.Save;
        public const string Saving = ModEditing.Saving;
        public const string CardHint = "Drag to move · scroll to zoom · the square always stays filled";
        public const string DetailsHint = "The image stays centred; the zoom enlarges it around its middle, mostly for the sideways view";
        public const string Upright = "Upright: fills the page";
        public const string Sideways = "Sideways: in a band next to the cards";
        public const string WholeImage = "Whole image";
        public const string OnThePhone = "On the phone";
        public const string SmallCard = "Card";
        public const string SmallDetails = "Details";
        public const string CardImageNote = "Saving also creates the small card image the libraries' cards show.";

        public const string SaveNotConnected = ModEditing.SaveNotConnected;
        public const string SaveRefused = "Not saved: the mod is being edited elsewhere.";
        public const string SaveModGone = ModEditing.SaveModGone;
        public const string SaveFailed = ModEditing.SaveFailed;

        public const string LeaveTitle = "Discard the new position?";
        public const string LeaveMessage = "The preview's new position is not saved.";
        public const string LeaveDiscard = ModEditing.LeaveDiscard;
        public const string LeaveKeepEditing = ModEditing.LeaveKeepEditing;

        /// <summary>
        /// "1.4×" or "1.25×": a zoom, to the hundredth it is kept to.
        /// </summary>
        public static string ZoomValue(double zoom) =>
            $"{zoom:0.0#}×";
    }
}
