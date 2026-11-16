using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The theme's choices on a settings page, with the current one selected.
/// Choosing one remembers it and applies it at once.
/// </summary>
public sealed class ThemeChoices
{
    private readonly ThemeService _themeService;

    /// <summary>
    /// Follow the device, light and dark, in that order.
    /// Tapping one runs its <see cref="FilterChip.SelectCommand"/>.
    /// </summary>
    public IReadOnlyList<FilterChip> Chips { get; }

    /// <param name="themeService">Remembers and applies the choice.</param>
    /// <param name="followDeviceLabel">The first choice's text, which names the device: "Follow phone", "Follow Windows".</param>
    /// <param name="errorReporter">Where choosing reports a failure.</param>
    public ThemeChoices(ThemeService themeService, string followDeviceLabel, IErrorReporter errorReporter)
    {
        _themeService = themeService;

        RelayCommand selectCommand = new RelayCommand(Select, null, errorReporter, DisplayableText.Actions.Settings.ChooseTheme);
        Chips = new FilterChip[]
        {
            new FilterChip(followDeviceLabel, ThemeChoice.System, AppColors.FilterAll, selectCommand),
            new FilterChip(DisplayableText.Settings.ThemeLight, ThemeChoice.Light, AppColors.ThemeLight, selectCommand),
            new FilterChip(DisplayableText.Settings.ThemeDark, ThemeChoice.Dark, AppColors.ThemeDark, selectCommand)
        };

        ShowChoice(_themeService.Choice);
    }

    private void Select(object? parameter)
    {
        if (parameter is not FilterChip chip || chip.Value is not ThemeChoice choice)
            return;

        _themeService.Choose(choice);
        ShowChoice(choice);
    }

    private void ShowChoice(ThemeChoice choice)
    {
        foreach (FilterChip chip in Chips)
            chip.IsSelected = chip.Value is ThemeChoice chipChoice && chipChoice == choice;
    }
}
