using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.ViewModels.Import;
using AzurLaneModManager.DesktopApp.ViewModels.Maintenance;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.DesktopApp.ViewModels.Home;

/// <summary>
/// The home page: status cards for the mod server, unfinished uploads, the library's storage and updates, the mod library tile, and the import and maintenance actions.
/// The mod server's card follows the search for it, the unfinished uploads' card the mod server's drafts, the updates' card the update check; the storage's card comes later.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    private readonly SectionNavigator _sectionNavigator;
    private readonly INavigationService _navigationService;
    private readonly UpdateCardViewModel _updateCard;

    /// <summary>
    /// The same card the sidebar shows.
    /// </summary>
    public StatusCard ModServerCard { get; }

    /// <summary>
    /// Counts the unfinished uploads, which the import's start lists.
    /// </summary>
    public StatusCard UploadsCard { get; }

    /// <summary>
    /// Whether a newer version is available; a click opens the settings at their update row, where the update is started.
    /// </summary>
    public StatusCard UpdatesCard { get; }

    /// <summary>
    /// The files from Android waiting to be imported, which colour the import tile.
    /// </summary>
    public WaitingGameFilesViewModel WaitingGameFiles { get; }

    /// <summary>
    /// The page is shown: the mod server is asked again for its version and the latest release.
    /// </summary>
    public ICommand AppearingCommand { get; }

    public ICommand OpenLibraryCommand { get; }

    public ICommand OpenImportCommand { get; }

    /// <summary>
    /// Maintenance is part of the settings: their section shows, with the maintenance page on top.
    /// </summary>
    public ICommand OpenMaintenanceCommand { get; }

    /// <summary>
    /// Says when the update started before this start did not go through.
    /// </summary>
    public ICommand ReportFinishedUpdateCommand { get; }

    public HomeViewModel(
        SectionNavigator sectionNavigator,
        INavigationService navigationService,
        ModServerCardViewModel modServerCard,
        UnfinishedUploadsViewModel unfinishedUploads,
        WaitingGameFilesViewModel waitingGameFiles,
        UpdateCardViewModel updateCard,
        DesktopUpdateViewModel desktopUpdate,
        VersionRecheckService versionRecheckService,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _sectionNavigator = sectionNavigator;
        _navigationService = navigationService;
        _updateCard = updateCard;

        ModServerCard = modServerCard.Card;
        UploadsCard = unfinishedUploads.Card;
        WaitingGameFiles = waitingGameFiles;
        UpdatesCard = updateCard.CreateOverviewCard(CreateAsyncCommand(DisplayableText.Actions.Home.ClickUpdates, OpenUpdatesAsync));
        ReportFinishedUpdateCommand = desktopUpdate.ReportFinishedUpdateCommand;
        AppearingCommand = CreateCommand(DisplayableText.Actions.Home.Start, versionRecheckService.Start);
        OpenLibraryCommand = CreateSectionCommand(DisplayableText.Actions.Navigation.OpenModLibrary, DesktopSection.ModLibrary);
        OpenImportCommand = CreateSectionCommand(DisplayableText.Actions.Navigation.OpenImport, DesktopSection.Import);
        OpenMaintenanceCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenLibraryMaintenance, OpenMaintenanceAsync);
    }

    private ICommand CreateSectionCommand(string name, DesktopSection section) =>
        CreateAsyncCommand(name, () => _sectionNavigator.ShowAsync(section));

    // The first page, as the update row is not on a page opened from the settings.
    private async Task OpenUpdatesAsync()
    {
        _updateCard.RequestShow();
        await _sectionNavigator.ShowFirstPageAsync(DesktopSection.Settings);
    }

    private async Task OpenMaintenanceAsync()
    {
        await _sectionNavigator.ShowAsync(DesktopSection.Settings);
        await _navigationService.PushAsync<LibraryMaintenanceViewModel>();
    }
}
