using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;

namespace AzurLaneModManager.Ui.Theme;

/// <summary>
/// The colours all the apps share, as hex codes ("#RRGGBB", or "#AARRGGBB" with transparency), so any app can turn them into its own colour type.
/// Colours that belong together are in a group of their own.
/// Colours that differ between the light and dark theme come as a Light and a Dark pair.
/// </summary>
public static class AppPalette
{
    /// <summary>Text and icons drawn on top of a coloured background, and the text colours of the pages.</summary>
    public static class Text
    {
        public const string OnAccent = "#FFFFFF";
        public const string NavigationBar = "#FFFFFF";

        // The text on a page, and the hint in an empty text field.
        // Set explicitly (not left to the platform's defaults) so they change together with the theme while the app is open.
        public const string BodyLight = "#1F2933";
        public const string BodyDark = "#F1F3F5";
        public const string PlaceholderLight = "#7A8593";
        public const string PlaceholderDark = "#9AA3AE";
    }

    /// <summary>Install statuses: the same colour wherever a status shows.</summary>
    public static class Status
    {
        public const string Installed = "#2E7D32";
        public const string Pending = "#1565C0";
        public const string Warning = "#EF6C00";
        public const string Problem = "#C62828";

        /// <summary>A mod the mod server deleted while it is installed: between the warning and the problem, to tell it from both.</summary>
        public const string Deleted = "#D84315";
        public const string NotInstalled = "#616161";

        /// <summary>Something new the user may take or leave, such as a newer version: no problem, so not a warning colour.</summary>
        public const string Available = "#0288D1";
    }

    /// <summary>Shizuku states.</summary>
    public static class Shizuku
    {
        public const string Ready = Status.Installed;
        public const string NeedsAttention = Status.Warning;
        public const string Unavailable = Status.Problem;
    }

    /// <summary>The choices of the filters. Only the state and subtype options have colours of their own.</summary>
    public static class Filter
    {
        /// <summary>The "all" choice of a filter, and the neutral colour of options that have no colour of their own.</summary>
        public const string All = "#546E7A";

        /// <summary>How see-through the tint of a selected filter or option is (0 to 1).</summary>
        public const float SelectionTintAlpha = 0.16f;
    }

    /// <summary>The subtypes of a skin: how it is animated.</summary>
    public static class SubType
    {
        public const string Static = "#9E9E9E";
        public const string Dynamic = "#87CEEB";
        public const string Live2D = "#F48FB1";

        /// <summary>How see-through the tint of a mod's subtype behind its name is, on a card or in a list (0 to 1).</summary>
        public const float TintAlpha = 0.22f;

        private static readonly Dictionary<SkinSubType, string> ColorsBySubType = new Dictionary<SkinSubType, string>
        {
            [SkinSubType.Static] = Static,
            [SkinSubType.Dynamic] = Dynamic,
            [SkinSubType.Live2D] = Live2D
        };

        /// <summary>
        /// The colour of a skin subtype.
        /// </summary>
        public static string For(SkinSubType subType) =>
            ColorsBySubType[subType];

        /// <summary>
        /// The colour of a stored subtype (<see cref="ModDetails.SubCategory"/>); one that is not a known skin subtype gets the neutral filter colour.
        /// </summary>
        public static string For(string? subType) =>
            SkinSubTypes.TryParse(subType, out SkinSubType knownSubType) ? For(knownSubType) : Filter.All;
    }

    /// <summary>The theme choices in the settings (the "follow the system" choice uses <see cref="Filter.All"/>).</summary>
    public static class ThemeChoice
    {
        public const string Light = "#F9A825";
        public const string Dark = "#5C6BC0";
    }

    /// <summary>The page behind everything.</summary>
    public static class Page
    {
        public const string BackgroundLight = "#FFFFFF";
        public const string BackgroundDark = "#121212";
    }

    /// <summary>The app avoids borders: surfaces are told apart by their fill instead.</summary>
    public static class Surface
    {
        public const string CardLight = "#F2F4F7";
        public const string CardDark = "#23272E";

        /// <summary>
        /// Behind a mod's preview image on its card: a quiet grey, slightly darker than the card, so an image that does not fill the area sits on a neutral background
        ///  instead of a random colour.
        /// </summary>
        public const string PreviewLight = "#E4E7EC";
        public const string PreviewDark = "#30353D";

        public const string SearchLight = "#F2F4F7";
        public const string SearchDark = "#2A2F37";

        /// <summary>A thin line between two rows that share one card.</summary>
        public const string DividerLight = "#E6EAF0";
        public const string DividerDark = "#2F343C";

        /// <summary>The dimmed area behind a popup.</summary>
        public const string PopupBackdrop = "#80000000";

        /// <summary>
        /// A window that floats above the page, such as the progress window: lighter than the page in the dark theme, and lifted from it by a shadow in the light theme.
        /// </summary>
        public const string FloatingLight = "#FFFFFF";
        public const string FloatingDark = "#1E2530";
        public const string FloatingShadow = "#000000";
    }

    /// <summary>The accent of the home page: the library tile, the icons on tinted squares and the main action button.</summary>
    public static class Accent
    {
        public const string TileLight = "#E3EEFB";
        public const string TileDark = "#1A2A44";

        /// <summary>An icon or a secondary line on a tile or a tinted square.</summary>
        public const string IconLight = "#1565C0";
        public const string IconDark = "#90CAF9";

        /// <summary>The fill of the main action button, with <see cref="Text.OnAccent"/> on it.</summary>
        public const string Action = "#1565C0";

        /// <summary>How see-through the tinted square behind an icon is (0 to 1).</summary>
        public const float IconTintAlpha = 0.22f;

        /// <summary>How see-through the tint of a status card that needs attention is (0 to 1).</summary>
        public const float AttentionTintAlpha = 0.18f;
    }

    /// <summary>
    /// The mod details page, which lies over the mod's preview image, in both apps.
    /// Where the text sits, the image is darkened in the dark theme and faded into white in the light theme; the texts and the see-through cards are made for that.
    /// Each colour comes as the dark one and the light one, whose name ends in Light; the round back button over the image is the same in both themes.
    /// </summary>
    public static class Details
    {
        /// <summary>The page where the image does not reach, and what the fades end in there.</summary>
        public const string Page = "#121212";
        public const string PageLight = AppPalette.Page.BackgroundLight;

        /// <summary>The fades over the image, from not at all to almost covering it.</summary>
        public const string ScrimClear = "#00121212";
        public const string ScrimFaint = "#59121212";
        public const string ScrimStrong = "#D1121212";
        public const string ScrimFull = "#F0121212";
        public const string ScrimClearLight = "#00FFFFFF";
        public const string ScrimFaintLight = "#59FFFFFF";
        public const string ScrimStrongLight = "#D1FFFFFF";
        public const string ScrimFullLight = "#F0FFFFFF";

        public const string Text = "#F1F3F5";
        public const string TextLight = AppPalette.Text.BodyLight;
        /// <summary>The line under the name.</summary>
        public const string SecondaryText = "#C3CAD3";
        public const string SecondaryTextLight = "#3E4C59";
        /// <summary>The names of the rows, and a text that stands in for a missing one.</summary>
        public const string LabelText = "#9AA3AE";
        public const string LabelTextLight = "#5F6B7A";

        /// <summary>A card, slightly see-through so the image shows.</summary>
        public const string Card = "#D123272E";
        public const string CardLight = "#F2E9ECF1";
        /// <summary>A button or a chip on the page or on a card.</summary>
        public const string Control = "#2F343C";
        public const string ControlLight = "#DCE1E8";
        /// <summary>The line between two rows of a card.</summary>
        public const string Divider = "#14FFFFFF";
        public const string DividerLight = "#14000000";
        /// <summary>The round back button over the image, the same in both themes.</summary>
        public const string BackButton = "#8C121212";

        /// <summary>The card that says what stopped an install, and its warning icon.</summary>
        public const string ProblemCard = "#F03A2A1A";
        public const string ProblemCardLight = "#FFF3E0";
        public const string ProblemIcon = "#FFB74D";
        public const string ProblemIconLight = "#B85C00";

        /// <summary>A text field on a card (the desktop's editing of a mod): darker than the card in the dark theme, white in the light theme.</summary>
        public const string Field = "#1B1E23";
        public const string FieldLight = "#FFFFFF";
        /// <summary>The bar along the bottom that says what changed, with Discard and Save.</summary>
        public const string ChangesBar = "#1A2A44";
        public const string ChangesBarLight = Accent.TileLight;
        /// <summary>The dot in that bar, and the text of its Discard button.</summary>
        public const string ChangesDot = "#42A5F5";
        public const string ChangesDotLight = Accent.Action;
        public const string ChangesSecondaryText = "#B7C3D3";
        public const string ChangesSecondaryTextLight = "#46607E";
        /// <summary>The card with the button that deletes the mod: tinted red, as the changes bar is tinted blue.</summary>
        public const string DeleteCard = "#3A1C20";
        public const string DeleteCardLight = Selection.DeleteLight;
    }

    /// <summary>
    /// The desktop app's preview editor, which follows the theme.
    /// Its views of the details page use the <see cref="Details"/> colours, as they show how that page will look.
    /// </summary>
    public static class Editor
    {
        public const string PageLight = Page.BackgroundLight;
        public const string PageDark = Page.BackgroundDark;

        /// <summary>The area the frames lie on: a quiet grey in the light theme, so a bright image still has an edge.</summary>
        public const string CanvasLight = "#E4E7EC";
        public const string CanvasDark = "#0B0C0E";

        /// <summary>The panel beside it with the whole image and the phone's views.</summary>
        public const string PanelLight = Surface.CardLight;
        public const string PanelDark = "#181A1F";

        /// <summary>The tabs' track.</summary>
        public const string TabsLight = "#E6EAF0";
        public const string TabsDark = "#23272E";

        /// <summary>The back button and Reset.</summary>
        public const string ControlLight = SecondaryButton.BackgroundLight;
        public const string ControlDark = Details.Control;

        public const string TextLight = Text.BodyLight;
        public const string TextDark = Details.Text;

        /// <summary>The panel's titles and the captions, darker than a hint in the light theme so the small text stays readable.</summary>
        public const string LabelTextLight = "#5F6B7A";
        public const string LabelTextDark = Details.LabelText;

        /// <summary>The line around a frame, the part of the whole image the card shows, and the zoom's handle.</summary>
        public const string FrameLight = Accent.Action;
        public const string FrameDark = Details.ChangesDot;

        /// <summary>Why saving failed.</summary>
        public const string ProblemTextLight = "#B85C00";
        public const string ProblemTextDark = Details.ProblemIcon;
    }

    /// <summary>The desktop app's sidebar: a quiet strip next to the page, with the chosen section tinted in the accent.</summary>
    public static class Sidebar
    {
        public const string BackgroundLight = "#F2F4F7";
        public const string BackgroundDark = "#181B20";

        /// <summary>The background, see-through: the end of a fade out of the sidebar (the desktop's mod details).</summary>
        public const string BackgroundClearLight = "#00F2F4F7";
        public const string BackgroundClearDark = "#00181B20";

        /// <summary>The text and icon of a section that is not the chosen one.</summary>
        public const string ItemTextLight = "#3E4C59";
        public const string ItemTextDark = "#C3CAD3";

        /// <summary>The box at the bottom with the mod server's state.</summary>
        public const string StatusLight = "#E6EAF0";
        public const string StatusDark = "#1F2329";

        /// <summary>How see-through the accent behind the chosen section is (0 to 1).</summary>
        public const float SelectedTintAlpha = 0.32f;
    }

    /// <summary>
    /// Selecting several mods in the desktop app's library: the selected card's ring and check mark, and the bar's Delete.
    /// The bar itself is tinted as the home page's library tile (<see cref="Accent.TileLight"/>).
    /// </summary>
    public static class Selection
    {
        public const string RingLight = "#1565C0";
        public const string RingDark = "#42A5F5";
        /// <summary>The circle on a card that is not selected, over its preview, with a light edge.</summary>
        public const string CheckEmpty = "#73121212";
        public const string CheckEdge = "#F1F3F5";
        public const string DeleteLight = "#FDE3E3";
        public const string DeleteDark = "#38C62828";
        public const string DeleteTextLight = "#B71C1C";
        public const string DeleteTextDark = "#FFCDD2";

        /// <summary>How visible a card that is not selected is while others are (0 to 1).</summary>
        public const double UnselectedOpacity = 0.75;
    }

    /// <summary>The heart of a favourite, and the filter that shows only those.</summary>
    public static class Favourite
    {
        public const string Heart = "#F0436A";
        /// <summary>The outline of a mod that is no favourite, over its preview.</summary>
        public const string HeartEmpty = "#FFFFFF";
        /// <summary>The filling of that outline, so it stands out on a light preview.</summary>
        public const string HeartEmptyFill = "#40000000";
        /// <summary>The shadow of a heart over a mod's preview.</summary>
        public const string Shadow = "#000000";
        /// <summary>How visible that shadow is (0 to 1).</summary>
        public const float ShadowOpacity = 0.5f;
    }

    public static class SecondaryButton
    {
        public const string BackgroundLight = "#E6EAF0";
        public const string BackgroundDark = "#2F343C";
        public const string TextLight = "#1F2933";
        public const string TextDark = "#F1F3F5";
    }

    /// <summary>The placeholder shown on a mod card until its preview image is available.</summary>
    public static class Placeholder
    {
        private static readonly string[] Backgrounds =
        [
            "#355C7D",
            "#6C5B7B",
            "#2A7B7B",
            "#7B5B3A",
            "#5B7B3A",
            "#7B3A5B",
            "#3A5B7B",
            "#4E5D6C"
        ];

        /// <summary>
        /// A background for a mod's placeholder, always the same one for the same mod name.
        /// </summary>
        public static string ForName(string modName) =>
            Backgrounds[modName.Sum(letter => (int)letter) % Backgrounds.Length];

        /// <summary>
        /// The background at a position, for a row of made-up cards; the colours repeat after the last one.
        /// </summary>
        public static string At(int index) =>
            Backgrounds[index % Backgrounds.Length];
    }
}
