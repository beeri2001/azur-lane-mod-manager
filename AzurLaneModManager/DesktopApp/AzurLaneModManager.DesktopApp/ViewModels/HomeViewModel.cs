using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The home page: status cards for the mod server, unfinished uploads and the library's storage, the mod library tile, and
/// the import and maintenance actions. The mod server's card follows the search for it; the other cards come later.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    private readonly SectionNavigator _sectionNavigator;

    /// <summary>
    /// The same card the sidebar shows.
    /// </summary>
    public StatusCard ModServerCard { get; }

    public StatusCard UploadsCard { get; }

    public StatusCard StorageCard { get; }

    public ICommand OpenLibraryCommand { get; }

    public ICommand OpenImportCommand { get; }

    /// <summary>
    /// Maintenance is part of the settings.
    /// </summary>
    public ICommand OpenMaintenanceCommand { get; }

    public HomeViewModel(
        SectionNavigator sectionNavigator,
        ModServerCardViewModel modServerCard,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _sectionNavigator = sectionNavigator;

        ModServerCard = modServerCard.Card;
        OpenLibraryCommand = CreateSectionCommand("Opening the mod library", DesktopSection.ModLibrary);
        OpenImportCommand = CreateSectionCommand("Opening the import", DesktopSection.Import);
        OpenMaintenanceCommand = CreateSectionCommand("Opening the maintenance", DesktopSection.Settings);
        UploadsCard = new StatusCard(DisplayableText.Desktop.UnfinishedUploads, OpenImportCommand);
        StorageCard = new StatusCard(DisplayableText.Desktop.LibraryStorage, OpenLibraryCommand);

        UploadsCard.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.ComesLater, AppColors.StatusNotInstalled, needsAttention: false);
        StorageCard.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.ComesLater, AppColors.StatusNotInstalled, needsAttention: false);
    }

    private ICommand CreateSectionCommand(string name, DesktopSection section) =>
        CreateAsyncCommand(name, () => _sectionNavigator.ShowAsync(section));
}
