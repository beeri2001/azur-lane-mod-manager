using System.Collections;
using Microsoft.UI.Xaml.Controls;

namespace AzurLaneModManager.DesktopApp.Views;

/// <summary>
/// Gives a <see cref="CollectionView"/> its scroll position back when it is shown again.
/// Windows builds the list again when the sidebar shows another section and then the list's own, and the list then starts at the top.
/// The keeper remembers the first item shown after each scroll, and scrolls back to that item when the list is loaded again, if it is still in the list.
/// The list stays hidden until it is back at that item, so it is never seen at the top first.
/// </summary>
public sealed class ScrollPositionKeeper
{
    private readonly CollectionView _list;
    private object? _firstShownItem;
    private bool _isScrollingBack;

    public ScrollPositionKeeper(CollectionView list)
    {
        _list = list;

        _list.Scrolled += OnScrolled;
        _list.Unloaded += OnUnloaded;
        _list.Loaded += OnLoaded;
    }

    private void OnScrolled(object? sender, ItemsViewScrolledEventArgs eventArgs)
    {
        // Read once the list has laid out the items it scrolled to, and shown from then on when it was scrolled back.
        _list.Dispatcher.Dispatch(RememberFirstShownItem);
        if (!_isScrollingBack)
            return;

        _isScrollingBack = false;
        _list.Dispatcher.Dispatch(Show);
    }

    private void RememberFirstShownItem()
    {
        int index = GetFirstShownIndex();
        if (index >= 0 && _list.ItemsSource is IList items && index < items.Count)
            _firstShownItem = items[index];
    }

    // Hidden while away when there is a place to come back to.
    private void OnUnloaded(object? sender, EventArgs eventArgs)
    {
        if (_firstShownItem is not null)
            _list.Opacity = 0;
    }

    // After the layout pass that loads the list, when its items are there to scroll to.
    private void OnLoaded(object? sender, EventArgs eventArgs) =>
        _list.Dispatcher.Dispatch(ScrollBack);

    private void ScrollBack()
    {
        object? item = _firstShownItem;
        int itemIndex = item is not null && _list.ItemsSource is IList items ? items.IndexOf(item) : -1;
        // Nothing to come back to, or the list kept its place.
        if (itemIndex <= 0 || itemIndex == GetFirstShownIndex())
        {
            Show();
            return;
        }

        _isScrollingBack = true;
        _list.ScrollTo(item, position: ScrollToPosition.Start, animate: false);
    }

    private void Show() =>
        _list.Opacity = 1;

    // From the list's panel: the Scrolled event's FirstVisibleItemIndex stays 0 on Windows.
    private int GetFirstShownIndex() =>
        _list.Handler?.PlatformView is ListViewBase platformList
            ? platformList.ItemsPanelRoot switch
            {
                ItemsStackPanel stackPanel => stackPanel.FirstVisibleIndex,
                ItemsWrapGrid wrapGrid => wrapGrid.FirstVisibleIndex,
                _ => -1
            }
            : -1;
}
