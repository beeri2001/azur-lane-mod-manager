using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// A mod card's picture, showing the <see cref="ModCard"/> it is given as its binding context.
/// </summary>
public partial class ModPreviewView : ContentView
{
    public ModPreviewView()
    {
        InitializeComponent();
    }
}
