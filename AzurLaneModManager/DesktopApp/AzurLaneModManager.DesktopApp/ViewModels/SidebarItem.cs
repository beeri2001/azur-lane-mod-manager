using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// One section in the sidebar: its icon and name, tinted in the accent while it is the one that shows.
/// </summary>
public sealed class SidebarItem : ObservableObject
{
    private bool _isSelected;

    public DesktopSection Section { get; }

    public string Title { get; }

    /// <summary>
    /// The section's icon, a glyph of <see cref="AppIcons"/>.
    /// </summary>
    public string Icon { get; }

    /// <summary>
    /// What clicking the section does; its parameter is this item.
    /// </summary>
    public ICommand SelectCommand { get; }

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
    /// The accent, see-through, while the section shows; otherwise nothing.
    /// </summary>
    public Color SelectionTint => _isSelected ? AppColors.SidebarSelectedTint : Colors.Transparent;

    public SidebarItem(DesktopSection section, string title, string icon, ICommand selectCommand)
    {
        Section = section;
        Title = title;
        Icon = icon;
        SelectCommand = selectCommand;
    }
}
