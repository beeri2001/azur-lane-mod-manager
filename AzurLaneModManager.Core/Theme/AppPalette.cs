namespace AzurLaneModManager.Core.Theme;

/// <summary>
/// The colours all the apps share, as hex codes (<c>#RRGGBB</c>, or <c>#AARRGGBB</c> with transparency), so any app
/// can turn them into its own colour type. Colours that differ between the light and dark theme come as a Light and
/// a Dark pair.
/// </summary>
public static class AppPalette
{
    /// <summary>Text and icons drawn on top of a coloured background.</summary>
    public const string OnAccent = "#FFFFFF";

    public const string NavigationBarText = "#FFFFFF";

    // Install statuses: the same colour wherever a status shows.
    public const string StatusInstalled = "#2E7D32";
    public const string StatusPending = "#1565C0";
    public const string StatusWarning = "#EF6C00";
    public const string StatusProblem = "#C62828";
    public const string StatusNotInstalled = "#616161";

    // Shizuku states.
    public const string ShizukuReady = StatusInstalled;
    public const string ShizukuNeedsAttention = StatusWarning;
    public const string ShizukuUnavailable = StatusProblem;

    /// <summary>The "all" choice of a filter. Types get a colour of their own from <see cref="TypeColors"/>.</summary>
    public const string FilterAll = "#546E7A";

    // Skin subtypes.
    public const string SubTypeStatic = "#9E9E9E";
    public const string SubTypeDynamic = "#87CEEB";
    public const string SubTypeLive2D = "#F48FB1";

    // The theme choices in the settings (the "follow the system" choice uses FilterAll).
    public const string ThemeLight = "#F9A825";
    public const string ThemeDark = "#5C6BC0";

    public const string ChipTextLight = "#1F2933";
    public const string ChipTextDark = "#F1F3F5";

    /// <summary>How see-through the tint of a selected filter or option is (0 to 1).</summary>
    public const float SelectionTintAlpha = 0.16f;

    /// <summary>The dimmed area behind a popup.</summary>
    public const string PopupBackdrop = "#80000000";

    // The page behind everything, and the text on it. Set explicitly (not left to the platform's defaults) so they change
    // together with the theme while the app is open.
    public const string PageBackgroundLight = "#FFFFFF";
    public const string PageBackgroundDark = "#121212";
    public const string BodyTextLight = "#1F2933";
    public const string BodyTextDark = "#F1F3F5";
    public const string PlaceholderTextLight = "#7A8593";
    public const string PlaceholderTextDark = "#9AA3AE";

    // The app avoids borders: surfaces are told apart by their fill instead.
    public const string CardBackgroundLight = "#F2F4F7";
    public const string CardBackgroundDark = "#23272E";

    /// <summary>
    /// Behind a mod's preview image on its card: a quiet grey, slightly darker than the card, so an image that does not
    /// fill the area sits on a neutral background instead of a random colour.
    /// </summary>
    public const string PreviewBackgroundLight = "#E4E7EC";
    public const string PreviewBackgroundDark = "#30353D";

    public const string SearchBackgroundLight = "#F2F4F7";
    public const string SearchBackgroundDark = "#2A2F37";

    public const string SecondaryButtonBackgroundLight = "#E6EAF0";
    public const string SecondaryButtonBackgroundDark = "#2F343C";
    public const string SecondaryButtonTextLight = "#1F2933";
    public const string SecondaryButtonTextDark = "#F1F3F5";

    /// <summary>
    /// Colours for the types (categories), chosen to look different from the status colours.
    /// </summary>
    public static readonly IReadOnlyList<string> TypeColors =
    [
        "#5C6BC0",
        "#00897B",
        "#8E24AA",
        "#6D4C41",
        "#D81B60",
        "#00838F",
        "#7B8B1F"
    ];

    /// <summary>
    /// Backgrounds for the placeholder shown on a mod card until its preview image is available.
    /// </summary>
    public static readonly IReadOnlyList<string> PlaceholderColors =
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
    /// The colour of a skin subtype (static, dynamic or live2d); any other subtype gets a colour picked from its name.
    /// </summary>
    public static string ForSubType(string subType)
    {
        return subType.ToLowerInvariant() switch
        {
            "static" => SubTypeStatic,
            "dynamic" => SubTypeDynamic,
            "live2d" => SubTypeLive2D,
            _ => PickForName(TypeColors, subType)
        };
    }

    /// <summary>
    /// Picks a colour for a name, always the same one for the same name.
    /// </summary>
    public static string PickForName(IReadOnlyList<string> palette, string name)
    {
        return palette[name.Sum(letter => (int)letter) % palette.Count];
    }
}
