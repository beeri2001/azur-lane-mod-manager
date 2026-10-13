using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Views;

/// <summary>
/// One of a few choices that lie next to each other in a settings card, showing the <see cref="FilterChip"/> it is given
/// as its binding context: tinted in the choice's colour while it is the chosen one.
/// </summary>
public partial class ChoiceView : ContentView
{
    public ChoiceView()
    {
        InitializeComponent();
    }
}
