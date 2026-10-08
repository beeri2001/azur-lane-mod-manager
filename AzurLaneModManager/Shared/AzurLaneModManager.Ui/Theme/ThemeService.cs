namespace AzurLaneModManager.Ui.Theme;

/// <summary>
/// Remembers the theme the user chose and applies it to the app. Until the user chooses, the app follows the device.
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
    /// <exception cref="InvalidOperationException">The current thread is not the main thread.</exception>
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
    /// <exception cref="InvalidOperationException">The current thread is not the main thread.</exception>
    public void Choose(ThemeChoice choice)
    {
        _choice = choice;
        Preferences.Default.Set(ThemePreferenceKey, choice.ToString());

        Apply();
    }
}
