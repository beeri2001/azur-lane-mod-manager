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
    private readonly UpdateCardViewModel _updateCard;
    private double _updatesRowHeight;

    protected override ScrollView SettingsScrollView => SettingsScroll;

    protected override View UpdateRow => UpdatesRow;

    public SettingsPage(SettingsViewModel viewModel, UpdateCardViewModel updateCard, IErrorReporter errorReporter)
        : base(updateCard, errorReporter)
    {
        _viewModel = viewModel;
        _updateCard = updateCard;

        InitializeComponent();
        BindingContext = viewModel;
        UpdatesRow.SizeChanged += OnUpdatesRowSizeChanged;
    }

    // A line the update adds to the row can push the row's buttons out of view.
    private void OnUpdatesRowSizeChanged(object? sender, EventArgs eventArgs)
    {
        bool hasGrown = _updatesRowHeight > 0 && UpdatesRow.Height > _updatesRowHeight;
        _updatesRowHeight = UpdatesRow.Height;
        if (hasGrown)
            _updateCard.RequestShow();
    }

    // The view model starts reading its values before the base follows a request to scroll to the update row.
    protected override void OnAppearing()
    {
        _viewModel.AppearingCommand.Execute(null);

        base.OnAppearing();
    }
}
