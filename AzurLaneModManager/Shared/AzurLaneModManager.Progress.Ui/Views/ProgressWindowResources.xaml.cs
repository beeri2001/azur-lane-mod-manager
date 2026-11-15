using AzurLaneModManager.Progress.Ui.ViewModels;

namespace AzurLaneModManager.Progress.Ui.Views;

/// <summary>
/// The page template that lays the <see cref="ProgressWindow"/> over every page.
/// An app that merges this into its resources (after the Ui project's styles) shows the window; it also registers a <see cref="ProgressWindowViewModel"/> and its
///  <see cref="IProgressTexts"/>.
/// </summary>
public partial class ProgressWindowResources : ResourceDictionary
{
    public ProgressWindowResources()
    {
        InitializeComponent();
    }
}
