using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The settings: for now the theme, offered as a list of choices with the current one selected.
/// </summary>
public sealed class SettingsViewModel
{
    private readonly ThemeService _themeService;

    /// <summary>
    /// Follow the phone, light and dark, in that order.
    /// </summary>
    public IList<FilterChip> ThemeChips { get; }

    public SettingsViewModel(ThemeService themeService)
    {
        _themeService = themeService;

        ThemeChips =
        [
            new FilterChip("Follow phone", ThemeChoice.System, AppColors.FilterAll),
            new FilterChip("Light", ThemeChoice.Light, AppColors.ThemeLight),
            new FilterChip("Dark", ThemeChoice.Dark, AppColors.ThemeDark)
        ];

        ShowChoice(_themeService.Choice);
    }

    /// <summary>
    /// The user tapped a theme: it is remembered and applied at once.
    /// </summary>
    public void SelectTheme(FilterChip chip)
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
