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
    private readonly UpdateCardViewModel _updateCard;
    private double _updatesRowHeight;

    public SettingsPage(SettingsViewModel viewModel, UpdateCardViewModel updateCard, IErrorReporter errorReporter)
        : base(updateCard, errorReporter)
    {
        _viewModel = viewModel;
        _updateCard = updateCard;

        InitializeComponent();
        BindingContext = _viewModel;
        UpdatesRow.SizeChanged += OnUpdatesRowSizeChanged;
    }

    // A line the update adds to the row can push the row's button out of view.
    private void OnUpdatesRowSizeChanged(object? sender, EventArgs eventArgs)
    {
        bool hasGrown = _updatesRowHeight > 0 && UpdatesRow.Height > _updatesRowHeight;
        _updatesRowHeight = UpdatesRow.Height;
        if (hasGrown)
            _updateCard.RequestShow();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.AppearingCommand.Execute(null);
        _viewModel.GameFileImport.LoadSentCountCommand.Execute(null);
    }
}
