using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Ui.Views;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The app's settings: the appearance, the connections (the mod server and Shizuku), and the credits.
/// Opened from the mod server card's "Newer version available", it scrolls to the update row.
/// </summary>
public partial class SettingsPage : SettingsPageBase
{
    protected override ScrollView SettingsScrollView => SettingsScroll;

    protected override View UpdateRow => UpdatesRow;

    private readonly SettingsViewModel _viewModel;

    public SettingsPage(SettingsViewModel viewModel, UpdateCardViewModel updateCard, IErrorReporter errorReporter)
        : base(updateCard, errorReporter)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.AppearingCommand.Execute(null);
    }
}
