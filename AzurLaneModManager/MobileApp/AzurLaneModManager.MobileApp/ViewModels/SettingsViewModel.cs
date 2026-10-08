using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The settings: for now the theme, offered as a list of choices with the current one selected.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ThemeService _themeService;

    /// <summary>
    /// Follow the phone, light and dark, in that order. Tapping one runs its <see cref="FilterChip.SelectCommand"/>.
    /// </summary>
    public IList<FilterChip> ThemeChips { get; }

    public SettingsViewModel(ThemeService themeService, IErrorReporter errorReporter) : base(errorReporter)
    {
        _themeService = themeService;

        RelayCommand selectThemeCommand = CreateCommand<FilterChip>("Choosing the theme", SelectTheme);
        ThemeChips =
        [
            new FilterChip(DisplayableText.Settings.ThemeFollowPhone, ThemeChoice.System, AppColors.FilterAll, selectThemeCommand),
            new FilterChip(DisplayableText.Settings.ThemeLight, ThemeChoice.Light, AppColors.ThemeLight, selectThemeCommand),
            new FilterChip(DisplayableText.Settings.ThemeDark, ThemeChoice.Dark, AppColors.ThemeDark, selectThemeCommand)
        ];

        ShowChoice(_themeService.Choice);
    }

    // The user tapped a theme: it is remembered and applied at once.
    private void SelectTheme(FilterChip chip)
    {
        if (chip.Value is not ThemeChoice choice)
            return;

        _themeService.Choose(choice);
        ShowChoice(choice);
    }

    private void ShowChoice(ThemeChoice choice)
    {
        foreach (FilterChip chip in ThemeChips)
            chip.IsSelected = chip.Value is ThemeChoice chipChoice && chipChoice == choice;
    }
}
