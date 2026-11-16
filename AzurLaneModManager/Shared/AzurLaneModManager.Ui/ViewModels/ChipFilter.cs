using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// One filter of a list, such as the type: a button that opens its options in the page's <see cref="FilterChooser"/>, "all" first.
/// Choosing an option closes the popup and applies at once (<see cref="SelectionChanged"/>).
/// </summary>
public sealed class ChipFilter : ObservableObject
{
    private readonly FilterChooser _chooser;
    private readonly string _allLabel;
    private readonly RelayCommand _selectCommand;
    private IReadOnlyList<FilterChip> _chips;
    private FilterChip _selectedChip;

    /// <summary>
    /// The filter's name ("Type"): the popup's title, and the button's text while nothing is chosen.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// "All" followed by the options of the last <see cref="ShowOptions"/>.
    /// </summary>
    public IReadOnlyList<FilterChip> Chips => _chips;

    public FilterChip SelectedChip
    {
        get => _selectedChip;
        private set
        {
            if (SetProperty(ref _selectedChip, value))
                OnPropertyChanged(nameof(ButtonText));
        }
    }

    /// <summary>
    /// What the chosen option stands for, or null while "all" is chosen.
    /// </summary>
    public object? SelectedValue => _selectedChip.Value;

    // Several filter buttons share the width of a narrow screen, so while nothing is chosen a button shows the short name of its filter ("Type") instead of the long
    //  "All types" option; the popup still says "All ...".

    /// <summary>
    /// The button's text: what is chosen, for example "skin", or the filter's name while nothing is.
    /// </summary>
    public string ButtonText => _selectedChip.Value is null ? Name : _selectedChip.Label;

    /// <summary>
    /// Open the popup with this filter's options.
    /// </summary>
    public ICommand OpenCommand { get; }

    /// <summary>
    /// The user chose an option.
    /// Not raised by <see cref="ShowOptions"/>, whose caller applies the filters itself.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <param name="name">The filter's name, for example "Type".</param>
    /// <param name="allLabel">The text of the option that filters nothing out, for example "All types".</param>
    /// <param name="chooser">The page's popup, which shows the options.</param>
    /// <param name="errorReporter">Where opening and choosing report a failure.</param>
    public ChipFilter(string name, string allLabel, FilterChooser chooser, IErrorReporter errorReporter)
    {
        Name = name;
        _allLabel = allLabel;
        _chooser = chooser;

        _selectCommand = new RelayCommand(Select, null, errorReporter, DisplayableText.Actions.Filters.ChooseOption);
        OpenCommand = new RelayCommand(_ => _chooser.Open(this), null, errorReporter, DisplayableText.Actions.Filters.Open);
        _selectedChip = new FilterChip(_allLabel, null, AppColors.FilterAll, _selectCommand) { IsSelected = true };
        _chips = new FilterChip[] { _selectedChip };
    }

    /// <summary>
    /// Offer these options after "all", in this order.
    /// The option that was chosen stays chosen when it is still there; otherwise "all" is.
    /// </summary>
    public void ShowOptions(IEnumerable<FilterOption> options)
    {
        object? selectedValue = _selectedChip.Value;

        FilterChip allChip = new FilterChip(_allLabel, null, AppColors.FilterAll, _selectCommand);
        List<FilterChip> chips = [allChip];
        chips.AddRange(options.Select(option => new FilterChip(option.Label, option.Value, option.Color, _selectCommand)));

        FilterChip selectedChip = chips.FirstOrDefault(chip => IsSameValue(chip.Value, selectedValue)) ?? allChip;
        selectedChip.IsSelected = true;

        _chips = chips;
        OnPropertyChanged(nameof(Chips));
        SelectedChip = selectedChip;
        _chooser.ShowNewOptionsOf(this);
    }

    /// <summary>
    /// Offer every text in <paramref name="values"/> once, in alphabetical order of their labels, ignoring case and empty texts; see <see cref="ShowOptions"/>.
    /// </summary>
    /// <param name="values">The texts, for example the type of every mod.</param>
    /// <param name="labelFor">What an option shows for its text.</param>
    /// <param name="colorFor">The colour of an option.</param>
    public void ShowValues(IEnumerable<string?> values, Func<string, string> labelFor, Func<string, Color> colorFor)
    {
        IEnumerable<string> query =
            from value in values
            where !string.IsNullOrEmpty(value)
            select value!;

        List<FilterOption> options = query
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(value => new FilterOption(labelFor(value), value, colorFor(value)))
            .OrderBy(option => option.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();

        ShowOptions(options);
    }

    /// <summary>
    /// Whether <paramref name="value"/> passes a filter of texts: always while "all" is chosen, otherwise when it is the chosen text, ignoring case.
    /// </summary>
    public bool Matches(string? value) =>
        _selectedChip.Value is not string selectedValue || string.Equals(value, selectedValue, StringComparison.OrdinalIgnoreCase);

    // Texts are compared ignoring case, as ShowValues joins them.
    private static bool IsSameValue(object? value, object? otherValue) =>
        value is string text && otherValue is string otherText
            ? string.Equals(text, otherText, StringComparison.OrdinalIgnoreCase)
            : Equals(value, otherValue);

    private void Select(object? parameter)
    {
        if (parameter is not FilterChip chip)
            return;

        foreach (FilterChip filterChip in _chips)
            filterChip.IsSelected = filterChip == chip;

        SelectedChip = chip;
        _chooser.Close();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
