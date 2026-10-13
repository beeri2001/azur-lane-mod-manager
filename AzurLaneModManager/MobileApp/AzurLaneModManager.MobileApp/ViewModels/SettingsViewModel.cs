using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The settings: the theme, offered as a list of choices with the current one selected, the mod server's address, and
/// the way to the Shizuku form.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ThemeService _themeService;
    private readonly ApiDiscoveryService _apiDiscoveryService;
    private readonly IDialogService _dialogService;

    /// <summary>
    /// Follow the phone, light and dark, in that order. Tapping one runs its <see cref="FilterChip.SelectCommand"/>.
    /// </summary>
    public IList<FilterChip> ThemeChips { get; }

    /// <summary>
    /// Ask for the address of the computer that runs the Api, for networks where the automatic search cannot work.
    /// </summary>
    public ICommand EnterServerAddressCommand { get; }

    public ICommand OpenShizukuFormCommand { get; }

    public SettingsViewModel(ThemeService themeService, ApiDiscoveryService apiDiscoveryService, IShizukuFormLauncher shizukuFormLauncher, IDialogService dialogService, IErrorReporter errorReporter) : base(errorReporter)
    {
        _themeService = themeService;
        _apiDiscoveryService = apiDiscoveryService;
        _dialogService = dialogService;

        EnterServerAddressCommand = CreateAsyncCommand("Entering the server address", EnterServerAddressAsync);
        OpenShizukuFormCommand = CreateAsyncCommand("Opening the Shizuku form", shizukuFormLauncher.ShowAsync);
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

    private async Task EnterServerAddressAsync()
    {
        string? address = await _dialogService.PromptAsync(
            DisplayableText.Settings.ServerAddressTitle,
            DisplayableText.Settings.ServerAddressMessage,
            DisplayableText.Settings.Connect,
            DisplayableText.Common.Cancel,
            _apiDiscoveryService.SavedAddress ?? string.Empty,
            Keyboard.Url);

        if (address is null)
            return;

        if (!await _apiDiscoveryService.UseAddressAsync(address))
            await _dialogService.AlertAsync(DisplayableText.Settings.CouldNotConnectTitle, DisplayableText.Settings.CouldNotConnectMessage(address), DisplayableText.Common.Ok);
    }
}
