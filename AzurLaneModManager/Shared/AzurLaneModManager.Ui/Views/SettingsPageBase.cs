using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// The settings page both apps share the behaviour of: opened from the mod server card's "Newer version available" (<see cref="UpdateCardViewModel.RequestShow"/>),
///  it scrolls to its update row.
/// A request while the page is not shown waits until it appears.
/// </summary>
public abstract class SettingsPageBase : ContentPage
{
    private readonly UpdateCardViewModel _updateCard;
    private readonly IErrorReporter _errorReporter;
    private bool _isShown;

    /// <summary>
    /// The page's scroll view, which holds <see cref="UpdateRow"/>.
    /// </summary>
    protected abstract ScrollView SettingsScrollView { get; }

    /// <summary>
    /// The row that shows whether a newer version is available.
    /// </summary>
    protected abstract View UpdateRow { get; }

    protected SettingsPageBase(UpdateCardViewModel updateCard, IErrorReporter errorReporter)
    {
        _updateCard = updateCard;
        _errorReporter = errorReporter;

        // The page lives as long as the app, so the subscription is never removed.
        _updateCard.ShowRequested += OnUpdateRowRequested;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _isShown = true;
        ShowUpdateRowWhenRequested();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _isShown = false;
    }

    private void OnUpdateRowRequested(object? sender, EventArgs eventArgs)
    {
        if (_isShown)
            ShowUpdateRowWhenRequested();
    }

    // A page that is shown again appears before its scroll view is back in the window, and a scroll before that is lost: it scrolls once the scroll view is loaded.
    private void ShowUpdateRowWhenRequested()
    {
        if (!_updateCard.TryTakeShowRequest())
            return;

        SettingsScrollView.Loaded -= OnSettingsScrollViewLoaded;
        if (SettingsScrollView.IsLoaded)
            ScrollToUpdateRowWhenLaidOut();
        else
            SettingsScrollView.Loaded += OnSettingsScrollViewLoaded;
    }

    private void OnSettingsScrollViewLoaded(object? sender, EventArgs eventArgs)
    {
        SettingsScrollView.Loaded -= OnSettingsScrollViewLoaded;
        ScrollToUpdateRowWhenLaidOut();
    }

    // A row that was not laid out yet has no place to scroll to; it is scrolled to once it has its size.
    private void ScrollToUpdateRowWhenLaidOut()
    {
        UpdateRow.SizeChanged -= OnUpdateRowSizeChanged;
        if (UpdateRow.Height > 0)
            ScrollToUpdateRow();
        else
            UpdateRow.SizeChanged += OnUpdateRowSizeChanged;
    }

    private void OnUpdateRowSizeChanged(object? sender, EventArgs eventArgs)
    {
        UpdateRow.SizeChanged -= OnUpdateRowSizeChanged;
        ScrollToUpdateRow();
    }

    private void ScrollToUpdateRow()
    {
        Task.Run(ScrollToUpdateRowAsync);

        async Task ScrollToUpdateRowAsync()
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

        // Centred rather than just made visible, which leaves the row against the bottom edge with the rest of its card cut off.
        Task ScrollAsync() =>
            SettingsScrollView.ScrollToAsync(UpdateRow, ScrollToPosition.Center, animated: true);
    }
}
