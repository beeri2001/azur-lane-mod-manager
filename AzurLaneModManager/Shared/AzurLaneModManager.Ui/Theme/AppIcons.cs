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

    // Each glyph is one character in Unicode's private-use range, written as its code so it reads the same in every editor.
    public const string ArrowLeft = "\uE048";
    public const string Check = "\uE06C";
    public const string ChevronDown = "\uE06D";
    public const string ChevronRight = "\uE06F";
    public const string ChevronUp = "\uE070";
    public const string CircleCheck = "\uE226";
    public const string CircleX = "\uE084";
    public const string Download = "\uE0B2";
    public const string FolderInput = "\uE334";
    public const string FolderOutput = "\uE337";

    /// <summary>Lucide's "house" (the font names the glyph by its older name, "home").</summary>
    public const string House = "\uE0F5";

    public const string LayoutGrid = "\uE0FF";
    public const string Library = "\uE100";
    public const string Play = "\uE13C";
    public const string RefreshCw = "\uE145";
    public const string Search = "\uE151";
    public const string Server = "\uE153";
    public const string Settings = "\uE154";
    public const string ShieldCheck = "\uE1FF";
    public const string Tag = "\uE17F";
    public const string Trash2 = "\uE18D";
    public const string TriangleAlert = "\uE193";
    public const string Wrench = "\uE1B1";
    public const string X = "\uE1B2";

    private const string FontFileName = "lucide.ttf";

    /// <summary>
    /// Registers the icon font, which this project embeds, under <see cref="FontFamily"/>; an app passes this to
    /// <see cref="FontsMauiAppBuilderExtensions.ConfigureFonts(MauiAppBuilder, Action{IFontCollection})"/>.
    /// </summary>
    /// <param name="fonts">The app's fonts.</param>
    public static void Register(IFontCollection fonts) =>
        fonts.AddEmbeddedResourceFont(typeof(AppIcons).Assembly, FontFileName, FontFamily);
}
