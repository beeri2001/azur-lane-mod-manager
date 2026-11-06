using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The popup that shows one <see cref="ChipFilter"/>'s options at a time; the filters of a page share one.
/// </summary>
public sealed class FilterChooser : ObservableObject
{
    private ChipFilter? _shownFilter;
    private bool _isOpen;
    private string _title = string.Empty;
    private IReadOnlyList<FilterChip> _chips = [];

    /// <summary>
    /// Whether the popup is showing.
    /// </summary>
    public bool IsOpen
    {
        get => _isOpen;
        private set => SetProperty(ref _isOpen, value);
    }

    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    /// <summary>
    /// The options the popup shows.
    /// </summary>
    public IReadOnlyList<FilterChip> Chips
    {
        get => _chips;
        private set => SetProperty(ref _chips, value);
    }

    /// <summary>
    /// Close the popup without choosing.
    /// </summary>
    public ICommand CloseCommand { get; }

    public FilterChooser(IErrorReporter errorReporter)
    {
        CloseCommand = new RelayCommand(_ => Close(), null, errorReporter, DisplayableText.Actions.Filters.ClosePopup);
    }

    /// <summary>
    /// Show <paramref name="filter"/>'s options.
    /// </summary>
    public void Open(ChipFilter filter)
    {
        _shownFilter = filter;
        Title = filter.Name;
        Chips = filter.Chips;
        IsOpen = true;
    }

    /// <summary>
    /// <paramref name="filter"/> has new options: the popup shows them when it shows that filter.
    /// </summary>
    public void ShowNewOptionsOf(ChipFilter filter)
    {
        if (filter == _shownFilter)
            Chips = filter.Chips;
    }

    public void Close() =>
        IsOpen = false;
}
