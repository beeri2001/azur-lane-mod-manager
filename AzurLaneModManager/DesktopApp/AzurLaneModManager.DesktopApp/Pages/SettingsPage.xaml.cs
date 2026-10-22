using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The settings section's first page, showing the <see cref="SettingsViewModel"/>. Opened from the mod server card's
/// "Newer version available", it scrolls to the update row.
/// </summary>
public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;
    private readonly UpdateCardViewModel _updateCard;
    private readonly IErrorReporter _errorReporter;
    private bool _isShown;

    public SettingsPage(SettingsViewModel viewModel, UpdateCardViewModel updateCard, IErrorReporter errorReporter)
    {
        _viewModel = viewModel;
        _updateCard = updateCard;
        _errorReporter = errorReporter;

        InitializeComponent();
        BindingContext = viewModel;

        // The page lives as long as the app, so the subscription is never removed.
        _updateCard.ShowRequested += OnUpdatesRowRequested;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _isShown = true;
        _viewModel.AppearingCommand.Execute(null);
        ShowUpdatesRowWhenRequested();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _isShown = false;
    }

    // A request while the page is not shown waits until it appears.
    private void OnUpdatesRowRequested(object? sender, EventArgs eventArgs)
    {
        if (_isShown)
            ShowUpdatesRowWhenRequested();
    }

    // A row that was not laid out yet has no place to scroll to; it is scrolled to once it has its size.
    private void ShowUpdatesRowWhenRequested()
    {
        if (!_updateCard.TryTakeShowRequest())
            return;

        if (UpdatesRow.Height > 0)
            ScrollToUpdatesRow();
        else
            UpdatesRow.SizeChanged += OnUpdatesRowSizeChanged;
    }

    private void OnUpdatesRowSizeChanged(object? sender, EventArgs eventArgs)
    {
        UpdatesRow.SizeChanged -= OnUpdatesRowSizeChanged;
        ScrollToUpdatesRow();
    }

    private void ScrollToUpdatesRow()
    {
        Task.Run(ScrollToUpdatesRowAsync);

        async Task ScrollToUpdatesRowAsync()
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(ScrollAsync);
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Scrolling to the update row");
            }
        }

        Task ScrollAsync() =>
            SettingsScroll.ScrollToAsync(UpdatesRow, ScrollToPosition.MakeVisible, animated: true);
    }
}
