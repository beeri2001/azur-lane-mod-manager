using System.Windows.Input;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// One choice of a filter, or of a setting with a few choices.
/// Its colour shows on the filter button when chosen, and next to it in the popup; a setting's choice (<see cref="Views.ChoiceView"/>) is tinted in it.
/// </summary>
public sealed class FilterChip : ObservableObject
{
    private bool _isSelected;

    public string Label { get; }

    /// <summary>
    /// What the choice stands for (a state, a type name or a setting's value), or null for "all".
    /// </summary>
    public object? Value { get; }

    public Color AccentColor { get; }

    /// <summary>
    /// What tapping the choice does; its parameter is this chip.
    /// Set by the view model that owns the chip.
    /// </summary>
    public ICommand? SelectCommand { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                OnPropertyChanged(nameof(SelectionTint));
        }
    }

    /// <summary>
    /// A see-through version of the colour while selected, otherwise nothing.
    /// </summary>
    public Color SelectionTint => _isSelected ? AccentColor.WithAlpha(AppColors.SelectionTintAlpha) : Colors.Transparent;

    public FilterChip(string label, object? value, Color accentColor, ICommand? selectCommand = null)
    {
        Label = label;
        Value = value;
        AccentColor = accentColor;
        SelectCommand = selectCommand;
    }
}
