using AzurLaneModManager.Mods.Classification;

namespace AzurLaneModManager.Ui.Theme;

/// <summary>
/// The colours from <see cref="AppPalette"/> (which holds the actual values, grouped) as MAUI colours under flat names, for both apps.
/// Code uses them directly and XAML through x:Static.
/// </summary>
public static class AppColors
{
    public static readonly Color OnAccent = FromHex(AppPalette.Text.OnAccent);
    public static readonly Color NavigationBarText = FromHex(AppPalette.Text.NavigationBar);

    public static readonly Color StatusInstalled = FromHex(AppPalette.Status.Installed);
    public static readonly Color StatusPending = FromHex(AppPalette.Status.Pending);
    public static readonly Color StatusWarning = FromHex(AppPalette.Status.Warning);
    public static readonly Color StatusProblem = FromHex(AppPalette.Status.Problem);
    public static readonly Color StatusDeleted = FromHex(AppPalette.Status.Deleted);
    public static readonly Color StatusNotInstalled = FromHex(AppPalette.Status.NotInstalled);
    public static readonly Color StatusAvailable = FromHex(AppPalette.Status.Available);

    public static readonly Color ShizukuReady = FromHex(AppPalette.Shizuku.Ready);
    public static readonly Color ShizukuNeedsAttention = FromHex(AppPalette.Shizuku.NeedsAttention);
    public static readonly Color ShizukuUnavailable = FromHex(AppPalette.Shizuku.Unavailable);

    public static readonly Color FilterAll = FromHex(AppPalette.Filter.All);

    public static readonly Color ThemeLight = FromHex(AppPalette.ThemeChoice.Light);
    public static readonly Color ThemeDark = FromHex(AppPalette.ThemeChoice.Dark);

    public static readonly Color PopupBackdrop = FromHex(AppPalette.Surface.PopupBackdrop);

    public static readonly Color PageBackgroundLight = FromHex(AppPalette.Page.BackgroundLight);
    public static readonly Color PageBackgroundDark = FromHex(AppPalette.Page.BackgroundDark);
    public static readonly Color BodyTextLight = FromHex(AppPalette.Text.BodyLight);
    public static readonly Color BodyTextDark = FromHex(AppPalette.Text.BodyDark);
    public static readonly Color PlaceholderTextLight = FromHex(AppPalette.Text.PlaceholderLight);
    public static readonly Color PlaceholderTextDark = FromHex(AppPalette.Text.PlaceholderDark);

    public static readonly Color CardBackgroundLight = FromHex(AppPalette.Surface.CardLight);
    public static readonly Color CardBackgroundDark = FromHex(AppPalette.Surface.CardDark);

    public static readonly Color DividerLight = FromHex(AppPalette.Surface.DividerLight);
    public static readonly Color DividerDark = FromHex(AppPalette.Surface.DividerDark);

    public static readonly Color PreviewBackgroundLight = FromHex(AppPalette.Surface.PreviewLight);
    public static readonly Color PreviewBackgroundDark = FromHex(AppPalette.Surface.PreviewDark);

    public static readonly Color FloatingBackgroundLight = FromHex(AppPalette.Surface.FloatingLight);
    public static readonly Color FloatingBackgroundDark = FromHex(AppPalette.Surface.FloatingDark);
    public static readonly Color FloatingShadow = FromHex(AppPalette.Surface.FloatingShadow);

    public static readonly Color AccentTileLight = FromHex(AppPalette.Accent.TileLight);
    public static readonly Color AccentTileDark = FromHex(AppPalette.Accent.TileDark);
    public static readonly Color AccentIconLight = FromHex(AppPalette.Accent.IconLight);
    public static readonly Color AccentIconDark = FromHex(AppPalette.Accent.IconDark);
    public static readonly Color AccentAction = FromHex(AppPalette.Accent.Action);
    public static readonly Color AccentIconTintLight = FromHex(AppPalette.Accent.IconLight).WithAlpha(AppPalette.Accent.IconTintAlpha);
    public static readonly Color AccentIconTintDark = FromHex(AppPalette.Accent.IconDark).WithAlpha(AppPalette.Accent.IconTintAlpha);

    public static readonly Color DetailsPage = FromHex(AppPalette.Details.Page);
    public static readonly Color DetailsScrimClear = FromHex(AppPalette.Details.ScrimClear);
    public static readonly Color DetailsScrimFaint = FromHex(AppPalette.Details.ScrimFaint);
    public static readonly Color DetailsScrimStrong = FromHex(AppPalette.Details.ScrimStrong);
    public static readonly Color DetailsScrimFull = FromHex(AppPalette.Details.ScrimFull);
    public static readonly Color DetailsPageLight = FromHex(AppPalette.Details.PageLight);
    public static readonly Color DetailsScrimClearLight = FromHex(AppPalette.Details.ScrimClearLight);
    public static readonly Color DetailsScrimStrongLight = FromHex(AppPalette.Details.ScrimStrongLight);
    public static readonly Color DetailsTextLight = FromHex(AppPalette.Details.TextLight);
    public static readonly Color DetailsSecondaryTextLight = FromHex(AppPalette.Details.SecondaryTextLight);
    public static readonly Color DetailsLabelTextLight = FromHex(AppPalette.Details.LabelTextLight);
    public static readonly Color DetailsCardLight = FromHex(AppPalette.Details.CardLight);
    public static readonly Color DetailsControlLight = FromHex(AppPalette.Details.ControlLight);
    public static readonly Color DetailsFieldLight = FromHex(AppPalette.Details.FieldLight);
    public static readonly Color DetailsProblemCardLight = FromHex(AppPalette.Details.ProblemCardLight);
    public static readonly Color DetailsChangesBarLight = FromHex(AppPalette.Details.ChangesBarLight);
    public static readonly Color DetailsChangesDotLight = FromHex(AppPalette.Details.ChangesDotLight);
    public static readonly Color DetailsChangesSecondaryTextLight = FromHex(AppPalette.Details.ChangesSecondaryTextLight);
    public static readonly Color DetailsDeleteCardLight = FromHex(AppPalette.Details.DeleteCardLight);
    public static readonly Color DetailsScrimFaintLight = FromHex(AppPalette.Details.ScrimFaintLight);
    public static readonly Color DetailsScrimFullLight = FromHex(AppPalette.Details.ScrimFullLight);
    public static readonly Color DetailsDividerLight = FromHex(AppPalette.Details.DividerLight);
    public static readonly Color DetailsProblemIconLight = FromHex(AppPalette.Details.ProblemIconLight);
    public static readonly Color DetailsText = FromHex(AppPalette.Details.Text);
    public static readonly Color DetailsSecondaryText = FromHex(AppPalette.Details.SecondaryText);
    public static readonly Color DetailsLabelText = FromHex(AppPalette.Details.LabelText);
    public static readonly Color DetailsCard = FromHex(AppPalette.Details.Card);
    public static readonly Color DetailsControl = FromHex(AppPalette.Details.Control);
    public static readonly Color DetailsDivider = FromHex(AppPalette.Details.Divider);
    public static readonly Color DetailsBackButton = FromHex(AppPalette.Details.BackButton);
    public static readonly Color DetailsProblemCard = FromHex(AppPalette.Details.ProblemCard);
    public static readonly Color DetailsProblemIcon = FromHex(AppPalette.Details.ProblemIcon);
    public static readonly Color DetailsField = FromHex(AppPalette.Details.Field);
    public static readonly Color DetailsChangesBar = FromHex(AppPalette.Details.ChangesBar);
    public static readonly Color DetailsChangesDot = FromHex(AppPalette.Details.ChangesDot);
    public static readonly Color DetailsChangesSecondaryText = FromHex(AppPalette.Details.ChangesSecondaryText);
    public static readonly Color DetailsDeleteCard = FromHex(AppPalette.Details.DeleteCard);

    public static readonly Color EditorPageLight = FromHex(AppPalette.Editor.PageLight);
    public static readonly Color EditorPageDark = FromHex(AppPalette.Editor.PageDark);
    public static readonly Color EditorCanvasLight = FromHex(AppPalette.Editor.CanvasLight);
    public static readonly Color EditorCanvasDark = FromHex(AppPalette.Editor.CanvasDark);
    public static readonly Color EditorPanelLight = FromHex(AppPalette.Editor.PanelLight);
    public static readonly Color EditorPanelDark = FromHex(AppPalette.Editor.PanelDark);
    public static readonly Color EditorTabsLight = FromHex(AppPalette.Editor.TabsLight);
    public static readonly Color EditorTabsDark = FromHex(AppPalette.Editor.TabsDark);
    public static readonly Color EditorControlLight = FromHex(AppPalette.Editor.ControlLight);
    public static readonly Color EditorControlDark = FromHex(AppPalette.Editor.ControlDark);
    public static readonly Color EditorTextLight = FromHex(AppPalette.Editor.TextLight);
    public static readonly Color EditorTextDark = FromHex(AppPalette.Editor.TextDark);
    public static readonly Color EditorLabelTextLight = FromHex(AppPalette.Editor.LabelTextLight);
    public static readonly Color EditorLabelTextDark = FromHex(AppPalette.Editor.LabelTextDark);
    public static readonly Color EditorFrameLight = FromHex(AppPalette.Editor.FrameLight);
    public static readonly Color EditorFrameDark = FromHex(AppPalette.Editor.FrameDark);
    public static readonly Color EditorProblemTextLight = FromHex(AppPalette.Editor.ProblemTextLight);
    public static readonly Color EditorProblemTextDark = FromHex(AppPalette.Editor.ProblemTextDark);

    public static readonly Color SearchBackgroundLight = FromHex(AppPalette.Surface.SearchLight);
    public static readonly Color SearchBackgroundDark = FromHex(AppPalette.Surface.SearchDark);

    public static readonly Color SelectionRingLight = FromHex(AppPalette.Selection.RingLight);
    public static readonly Color SelectionRingDark = FromHex(AppPalette.Selection.RingDark);
    public static readonly Color SelectionCheckEmpty = FromHex(AppPalette.Selection.CheckEmpty);
    public static readonly Color SelectionCheckEdge = FromHex(AppPalette.Selection.CheckEdge);
    public static readonly Color SelectionDeleteLight = FromHex(AppPalette.Selection.DeleteLight);
    public static readonly Color SelectionDeleteDark = FromHex(AppPalette.Selection.DeleteDark);
    public static readonly Color SelectionDeleteTextLight = FromHex(AppPalette.Selection.DeleteTextLight);
    public static readonly Color SelectionDeleteTextDark = FromHex(AppPalette.Selection.DeleteTextDark);
    public const double SelectionUnselectedOpacity = AppPalette.Selection.UnselectedOpacity;
    public static readonly Color FavouriteHeart = FromHex(AppPalette.Favourite.Heart);
    public static readonly Color FavouriteHeartEmpty = FromHex(AppPalette.Favourite.HeartEmpty);
    public static readonly Color FavouriteHeartEmptyFill = FromHex(AppPalette.Favourite.HeartEmptyFill);
    public static readonly Brush FavouriteShadow = new SolidColorBrush(FromHex(AppPalette.Favourite.Shadow));
    public const float FavouriteShadowOpacity = AppPalette.Favourite.ShadowOpacity;
    public static readonly Color FavouriteFilterOff = FromHex(AppPalette.Filter.All).WithAlpha(AppPalette.Filter.SelectionTintAlpha);
    public static readonly Color FavouriteFilterOn = FromHex(AppPalette.Favourite.Heart).WithAlpha(AppPalette.Filter.SelectionTintAlpha);
    public static readonly Color SecondaryButtonBackgroundLight = FromHex(AppPalette.SecondaryButton.BackgroundLight);
    public static readonly Color SecondaryButtonBackgroundDark = FromHex(AppPalette.SecondaryButton.BackgroundDark);
    public static readonly Color SecondaryButtonTextLight = FromHex(AppPalette.SecondaryButton.TextLight);
    public static readonly Color SecondaryButtonTextDark = FromHex(AppPalette.SecondaryButton.TextDark);

    public static readonly Color SidebarBackgroundLight = FromHex(AppPalette.Sidebar.BackgroundLight);
    public static readonly Color SidebarBackgroundDark = FromHex(AppPalette.Sidebar.BackgroundDark);
    public static readonly Color SidebarBackgroundClearLight = FromHex(AppPalette.Sidebar.BackgroundClearLight);
    public static readonly Color SidebarBackgroundClearDark = FromHex(AppPalette.Sidebar.BackgroundClearDark);
    public static readonly Color SidebarItemTextLight = FromHex(AppPalette.Sidebar.ItemTextLight);
    public static readonly Color SidebarItemTextDark = FromHex(AppPalette.Sidebar.ItemTextDark);
    public static readonly Color SidebarStatusLight = FromHex(AppPalette.Sidebar.StatusLight);
    public static readonly Color SidebarStatusDark = FromHex(AppPalette.Sidebar.StatusDark);
    public static readonly Color SidebarSelectedTint = FromHex(AppPalette.Accent.Action).WithAlpha(AppPalette.Sidebar.SelectedTintAlpha);

    /// <summary>How see-through the tint of a selected filter or option is.</summary>
    public const float SelectionTintAlpha = AppPalette.Filter.SelectionTintAlpha;

    /// <summary>How see-through the tint of a status card that needs attention is.</summary>
    public const float AttentionTintAlpha = AppPalette.Accent.AttentionTintAlpha;

    /// <summary>
    /// The colour of a skin subtype (static, dynamic, live2d).
    /// </summary>
    public static Color ForSubType(string subType) =>
        FromHex(AppPalette.SubType.For(subType));

    /// <summary>
    /// A faint tint of a mod's subtype behind its name, on a card or in a list; see-through when it has no subtype or is static, the plain case, so it looks like every
    ///  mod without a subtype.
    /// </summary>
    public static Color SubTypeTintFor(string? subType) =>
        string.IsNullOrEmpty(subType) || (SkinSubTypes.TryParse(subType, out SkinSubType knownSubType) && knownSubType == SkinSubType.Static)
            ? Colors.Transparent
            : ForSubType(subType).WithAlpha(AppPalette.SubType.TintAlpha);

    /// <summary>
    /// The colour of the placeholder on a mod's card, always the same one for the same mod name.
    /// </summary>
    public static Color PlaceholderFor(string modName) =>
        FromHex(AppPalette.Placeholder.ForName(modName));

    /// <summary>
    /// The placeholder colour at a position, for a row of made-up cards.
    /// </summary>
    public static Color PlaceholderAt(int index) =>
        FromHex(AppPalette.Placeholder.At(index));

    private static Color FromHex(string hex) =>
        Color.FromArgb(hex);
}
