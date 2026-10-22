using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The home page: status cards for the mod server, unfinished uploads, the library's storage and updates, the mod library
/// tile, and the import and maintenance actions. The mod server's card follows the search for it, the unfinished uploads'
/// card the mod server's drafts, the updates' card the update check; the storage's card comes later.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    private readonly SectionNavigator _sectionNavigator;

    /// <summary>
    /// The same card the sidebar shows.
    /// </summary>
    public StatusCard ModServerCard { get; }

    /// <summary>
    /// Counts the unfinished uploads, which the import's start lists.
    /// </summary>
    public StatusCard UploadsCard { get; }

    public StatusCard StorageCard { get; }

    /// <summary>
    /// Whether a newer version is available; the same card the settings show.
    /// </summary>
    public StatusCard UpdatesCard { get; }

    public ICommand OpenLibraryCommand { get; }

    public ICommand OpenImportCommand { get; }

    /// <summary>
    /// Maintenance is part of the settings.
    /// </summary>
    public ICommand OpenMaintenanceCommand { get; }

    public HomeViewModel(
        SectionNavigator sectionNavigator,
        ModServerCardViewModel modServerCard,
        UnfinishedUploadsViewModel unfinishedUploads,
        UpdateCardViewModel updateCard,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _sectionNavigator = sectionNavigator;

        ModServerCard = modServerCard.Card;
        UploadsCard = unfinishedUploads.Card;
        UpdatesCard = updateCard.Card;
        OpenLibraryCommand = CreateSectionCommand("Opening the mod library", DesktopSection.ModLibrary);
        OpenImportCommand = CreateSectionCommand("Opening the import", DesktopSection.Import);
        OpenMaintenanceCommand = CreateSectionCommand("Opening the maintenance", DesktopSection.Settings);
        StorageCard = new StatusCard(DisplayableText.Desktop.LibraryStorage, OpenLibraryCommand);

        StorageCard.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.ComesLater, AppColors.StatusNotInstalled, needsAttention: false);
    }

    private ICommand CreateSectionCommand(string name, DesktopSection section) =>
        CreateAsyncCommand(name, () => _sectionNavigator.ShowAsync(section));
}
