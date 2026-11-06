using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Ui.Views;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The settings section's first page, showing the <see cref="SettingsViewModel"/>.
/// Opened from the mod server card's "Newer version available", it scrolls to the update row.
/// </summary>
public partial class SettingsPage : SettingsPageBase
{
    private readonly SettingsViewModel _viewModel;

    protected override ScrollView SettingsScrollView => SettingsScroll;

    protected override View UpdateRow => UpdatesRow;

    public SettingsPage(SettingsViewModel viewModel, UpdateCardViewModel updateCard, IErrorReporter errorReporter)
        : base(updateCard, errorReporter)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = viewModel;
    }

    // The view model starts reading its values before the base follows a request to scroll to the update row.
    protected override void OnAppearing()
    {
        _viewModel.AppearingCommand.Execute(null);

        base.OnAppearing();
    }
}
