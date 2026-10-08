namespace AzurLaneModManager.Ui.Theme;

/// <summary>
/// The icons of both apps: the Lucide icon font (version 1.53.0, ISC licence, see Resources/Fonts/lucide-LICENSE.txt)
/// and its glyphs under Lucide's own icon names. A label shows an icon with <see cref="FontFamily"/> as its font and the
/// glyph as its text; XAML reaches both through x:Static.
/// </summary>
public static class AppIcons
{
    /// <summary>The font family name the apps register the icon font under.</summary>
    public const string FontFamily = "Lucide";

    public const string ArrowLeft = "";
    public const string Check = "";
    public const string ChevronDown = "";
    public const string ChevronUp = "";
    public const string CircleCheck = "";
    public const string CircleX = "";
    public const string Download = "";
    public const string LayoutGrid = "";
    public const string Library = "";
    public const string Play = "";
    public const string RefreshCw = "";
    public const string Search = "";
    public const string Server = "";
    public const string Settings = "";
    public const string ShieldCheck = "";
    public const string TriangleAlert = "";
    public const string X = "";

    private const string FontFileName = "lucide.ttf";

    /// <summary>
    /// Registers the icon font, which this project embeds, under <see cref="FontFamily"/>; an app passes this to
    /// <see cref="FontsMauiAppBuilderExtensions.ConfigureFonts(MauiAppBuilder, Action{IFontCollection})"/>.
    /// </summary>
    /// <param name="fonts">The app's fonts.</param>
    public static void Register(IFontCollection fonts) =>
        fonts.AddEmbeddedResourceFont(typeof(AppIcons).Assembly, FontFileName, FontFamily);
}
