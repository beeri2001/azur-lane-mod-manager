using AzurLaneModManager.MobileApp.Prototyping;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// What the user chose for the app's theme: follow the phone's setting, or always light or dark.
/// </summary>
public enum ThemeChoice
{
    System,
    Light,
    Dark
}

/// <summary>
/// Remembers the theme the user chose and applies it to the app. Until the user chooses, the app follows the phone.
/// </summary>
public sealed class ThemeService
{
    private const string ThemePreferenceKey = "AppTheme";

    private ThemeChoice _choice;

    public ThemeChoice Choice => _choice;

    public ThemeService()
    {
        _choice = Enum.TryParse(Preferences.Default.Get<string?>(ThemePreferenceKey, null), out ThemeChoice saved) ? saved : ThemeChoice.System;
    }

    /// <summary>
    /// Apply the remembered choice to the app; the app's colours change at once.
    /// </summary>
    public void Apply()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        if (Application.Current is not Application application)
            return;

        application.UserAppTheme = _choice switch
        {
            ThemeChoice.Light => AppTheme.Light,
            ThemeChoice.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }

    /// <summary>
    /// Remember a new choice and apply it.
    /// </summary>
    public void Choose(ThemeChoice choice)
    {
        _choice = choice;
        Preferences.Default.Set(ThemePreferenceKey, choice.ToString());

        Apply();
    }
}
