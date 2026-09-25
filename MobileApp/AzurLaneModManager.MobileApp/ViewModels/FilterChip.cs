using System.ComponentModel;
using System.Windows.Input;
using AzurLaneModManager.MobileApp.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// One choice of a filter. Its colour shows on the filter button when chosen, and next to it in the popup.
/// </summary>
public sealed class FilterChip : INotifyPropertyChanged
{
    private bool _isSelected;

    public string Label { get; }

    /// <summary>
    /// What the choice stands for (a <see cref="ModListStatus"/> or a type name), or null for "all".
    /// </summary>
    public object? Value { get; }

    public Color AccentColor { get; }

    /// <summary>
    /// What tapping the choice does; its parameter is this chip. Set by the view model that owns the chip.
    /// </summary>
    public ICommand? SelectCommand { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionTint)));
        }
    }

    /// <summary>
    /// A see-through version of the colour while selected, otherwise nothing.
    /// </summary>
    public Color SelectionTint => _isSelected ? AccentColor.WithAlpha(AppColors.SelectionTintAlpha) : Colors.Transparent;

    public event PropertyChangedEventHandler? PropertyChanged;

    public FilterChip(string label, object? value, Color accentColor, ICommand? selectCommand = null)
    {
        Label = label;
        Value = value;
        AccentColor = accentColor;
        SelectCommand = selectCommand;
    }
}
