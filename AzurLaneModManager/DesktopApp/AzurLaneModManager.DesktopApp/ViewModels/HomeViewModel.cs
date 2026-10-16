using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The home page: status cards for the mod server, unfinished uploads and the library's storage, the mod library tile, and
/// the import and maintenance actions. Until the app connects to the mod server, the cards say so.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    private readonly SectionNavigator _sectionNavigator;

    public StatusCard ModServerCard { get; }

    public StatusCard UploadsCard { get; }

    public StatusCard StorageCard { get; }

    public ICommand OpenLibraryCommand { get; }

    public ICommand OpenImportCommand { get; }

    /// <summary>
    /// Maintenance is part of the settings.
    /// </summary>
    public ICommand OpenMaintenanceCommand { get; }

    public HomeViewModel(SectionNavigator sectionNavigator, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _sectionNavigator = sectionNavigator;

        OpenLibraryCommand = CreateSectionCommand("Opening the mod library", DesktopSection.ModLibrary);
        OpenImportCommand = CreateSectionCommand("Opening the import", DesktopSection.Import);
        OpenMaintenanceCommand = CreateSectionCommand("Opening the maintenance", DesktopSection.Settings);
        ModServerCard = new StatusCard(DisplayableText.Desktop.ModServer, CreateSectionCommand("Opening the mod server's settings", DesktopSection.Settings));
        UploadsCard = new StatusCard(DisplayableText.Desktop.UnfinishedUploads, OpenImportCommand);
        StorageCard = new StatusCard(DisplayableText.Desktop.LibraryStorage, OpenLibraryCommand);

        ModServerCard.Show(DisplayableText.Desktop.ModServerNotConnected, DisplayableText.Desktop.ModServerNotConnectedHint, AppColors.StatusNotInstalled, needsAttention: false);
        UploadsCard.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.NeedsTheModServer, AppColors.StatusNotInstalled, needsAttention: false);
        StorageCard.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.NeedsTheModServer, AppColors.StatusNotInstalled, needsAttention: false);
    }

    private ICommand CreateSectionCommand(string name, DesktopSection section) =>
        CreateAsyncCommand(name, () => _sectionNavigator.ShowAsync(section));
}
