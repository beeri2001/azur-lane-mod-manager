using AzurLaneModManager.DesktopApp.ViewModels.Library;
using AzurLaneModManager.Ui.Views;


namespace AzurLaneModManager.DesktopApp.Views;

/// <summary>
/// The export's dialog, for the <see cref="ModExportDialogViewModel"/> it is given as its binding context.
/// </summary>
public partial class ModExportDialogView : PopupOverlay
{
    public ModExportDialogView()
    {
        InitializeComponent();
    }
}
