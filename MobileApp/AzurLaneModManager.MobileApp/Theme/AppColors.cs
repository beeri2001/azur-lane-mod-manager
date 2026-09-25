using AzurLaneModManager.Core.Theme;

namespace AzurLaneModManager.MobileApp.Theme;

/// <summary>
/// The colours from <see cref="AppPalette"/> (which holds the actual values, shared with the other apps) as MAUI
/// colours. Code uses them directly and XAML through <c>x:Static</c>.
/// </summary>
public static class AppColors
{
    public static readonly Color OnAccent = FromHex(AppPalette.OnAccent);
    public static readonly Color NavigationBarText = FromHex(AppPalette.NavigationBarText);

    public static readonly Color StatusInstalled = FromHex(AppPalette.StatusInstalled);
    public static readonly Color StatusPending = FromHex(AppPalette.StatusPending);
    public static readonly Color StatusWarning = FromHex(AppPalette.StatusWarning);
    public static readonly Color StatusProblem = FromHex(AppPalette.StatusProblem);
    public static readonly Color StatusNotInstalled = FromHex(AppPalette.StatusNotInstalled);

    public static readonly Color ShizukuReady = FromHex(AppPalette.ShizukuReady);
    public static readonly Color ShizukuNeedsAttention = FromHex(AppPalette.ShizukuNeedsAttention);
    public static readonly Color ShizukuUnavailable = FromHex(AppPalette.ShizukuUnavailable);

    public static readonly Color FilterAll = FromHex(AppPalette.FilterAll);

    public static readonly Color ThemeLight = FromHex(AppPalette.ThemeLight);
    public static readonly Color ThemeDark = FromHex(AppPalette.ThemeDark);

    public static readonly Color ChipTextLight = FromHex(AppPalette.ChipTextLight);
    public static readonly Color ChipTextDark = FromHex(AppPalette.ChipTextDark);

    public static readonly Color PopupBackdrop = FromHex(AppPalette.PopupBackdrop);

    public static readonly Color PageBackgroundLight = FromHex(AppPalette.PageBackgroundLight);
    public static readonly Color PageBackgroundDark = FromHex(AppPalette.PageBackgroundDark);
    public static readonly Color BodyTextLight = FromHex(AppPalette.BodyTextLight);
    public static readonly Color BodyTextDark = FromHex(AppPalette.BodyTextDark);
    public static readonly Color PlaceholderTextLight = FromHex(AppPalette.PlaceholderTextLight);
    public static readonly Color PlaceholderTextDark = FromHex(AppPalette.PlaceholderTextDark);

    public static readonly Color CardBackgroundLight = FromHex(AppPalette.CardBackgroundLight);
    public static readonly Color CardBackgroundDark = FromHex(AppPalette.CardBackgroundDark);

    public static readonly Color PreviewBackgroundLight = FromHex(AppPalette.PreviewBackgroundLight);
    public static readonly Color PreviewBackgroundDark = FromHex(AppPalette.PreviewBackgroundDark);

    public static readonly Color SearchBackgroundLight = FromHex(AppPalette.SearchBackgroundLight);
    public static readonly Color SearchBackgroundDark = FromHex(AppPalette.SearchBackgroundDark);

    public static readonly Color SecondaryButtonBackgroundLight = FromHex(AppPalette.SecondaryButtonBackgroundLight);
    public static readonly Color SecondaryButtonBackgroundDark = FromHex(AppPalette.SecondaryButtonBackgroundDark);
    public static readonly Color SecondaryButtonTextLight = FromHex(AppPalette.SecondaryButtonTextLight);
    public static readonly Color SecondaryButtonTextDark = FromHex(AppPalette.SecondaryButtonTextDark);

    /// <summary>How see-through the tint of a selected filter or option is.</summary>
    public const float SelectionTintAlpha = AppPalette.SelectionTintAlpha;

    /// <summary>
    /// The colour of a type (category), always the same one for the same type.
    /// </summary>
    public static Color ForType(string type)
    {
        return FromHex(AppPalette.PickForName(AppPalette.TypeColors, type));
    }

    /// <summary>
    /// The colour of a skin subtype (static, dynamic, live2d).
    /// </summary>
    public static Color ForSubType(string subType)
    {
        return FromHex(AppPalette.ForSubType(subType));
    }

    /// <summary>
    /// The colour of the placeholder on a mod's card, always the same one for the same mod name.
    /// </summary>
    public static Color PlaceholderFor(string modName)
    {
        return FromHex(AppPalette.PickForName(AppPalette.PlaceholderColors, modName));
    }

    private static Color FromHex(string hex)
    {
        return Color.FromArgb(hex);
    }
}
