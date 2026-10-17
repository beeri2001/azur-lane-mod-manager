using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// A mod card's name and subtitle, showing the <see cref="ModCard"/> it is given as its binding context.
/// </summary>
public partial class ModCardTextView : ContentView
{
    public ModCardTextView()
    {
        InitializeComponent();
    }
}
