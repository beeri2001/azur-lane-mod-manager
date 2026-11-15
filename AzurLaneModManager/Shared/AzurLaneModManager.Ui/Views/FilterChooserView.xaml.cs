using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// The popup of the <see cref="FilterChooser"/> it is given as its binding context.
/// </summary>
public partial class FilterChooserView : PopupOverlay
{
    public FilterChooserView()
    {
        InitializeComponent();
    }
}
