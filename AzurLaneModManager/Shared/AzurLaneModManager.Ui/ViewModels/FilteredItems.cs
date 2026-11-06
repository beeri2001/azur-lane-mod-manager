using System.Collections.ObjectModel;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The items a filtered list shows.
/// <see cref="Show"/> changes the list in place instead of clearing and refilling it, so the list keeps its scroll position: an item that is no longer shown is
///  removed, an item that is new (or now matches) is inserted where it belongs, and every other item is not touched (an item that changed updates itself).
/// </summary>
public sealed class FilteredItems<TItem> where TItem : class
{
    public ObservableCollection<TItem> Items { get; } = [];

    /// <summary>
    /// Show exactly <paramref name="matches"/>, in this order.
    /// </summary>
    public void Show(IReadOnlyList<TItem> matches)
    {
        HashSet<TItem> shown = matches.ToHashSet();

        for (int index = Items.Count - 1; index >= 0; index--)
        {
            if (!shown.Contains(Items[index]))
                Items.RemoveAt(index);
        }

        for (int index = 0; index < matches.Count; index++)
        {
            if (index >= Items.Count || Items[index] != matches[index])
                Items.Insert(index, matches[index]);
        }

        while (Items.Count > matches.Count)
            Items.RemoveAt(Items.Count - 1);
    }
}
