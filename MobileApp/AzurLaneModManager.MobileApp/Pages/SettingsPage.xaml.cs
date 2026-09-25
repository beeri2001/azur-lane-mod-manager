using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The app's settings. For now that is the theme.
/// </summary>
public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage(SettingsViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;
    }

    private void OnThemeOptionTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Parameter is FilterChip chip)
            _viewModel.SelectTheme(chip);
    }
}
