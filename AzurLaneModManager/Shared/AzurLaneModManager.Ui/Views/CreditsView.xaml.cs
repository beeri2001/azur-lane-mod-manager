using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// The credits, showing the <see cref="CreditsViewModel"/> it is given as its binding context; each app's credits page
/// places it.
/// </summary>
public partial class CreditsView : ContentView
{
    public CreditsView()
    {
        InitializeComponent();
    }
}
