using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.ViewModels.Import;
using AzurLaneModManager.DesktopApp.ViewModels.Maintenance;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Home;

/// <summary>
/// The home page: status cards for the mod server, unfinished uploads, the library's storage and updates, the mod library
/// tile, and the import and maintenance actions. The mod server's card follows the search for it, the unfinished uploads'
/// card the mod server's drafts, the updates' card the update check; the storage's card comes later.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    private readonly SectionNavigator _sectionNavigator;
    private readonly INavigationService _navigationService;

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
    /// Maintenance is part of the settings: their section shows, with the maintenance page on top.
    /// </summary>
    public ICommand OpenMaintenanceCommand { get; }

    public HomeViewModel(
        SectionNavigator sectionNavigator,
        INavigationService navigationService,
        ModServerCardViewModel modServerCard,
        UnfinishedUploadsViewModel unfinishedUploads,
        UpdateCardViewModel updateCard,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _sectionNavigator = sectionNavigator;
        _navigationService = navigationService;

        ModServerCard = modServerCard.Card;
        UploadsCard = unfinishedUploads.Card;
        UpdatesCard = updateCard.Card;
        OpenLibraryCommand = CreateSectionCommand(DisplayableText.Actions.Navigation.OpenModLibrary, DesktopSection.ModLibrary);
        OpenImportCommand = CreateSectionCommand(DisplayableText.Actions.Navigation.OpenImport, DesktopSection.Import);
        OpenMaintenanceCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenLibraryMaintenance, OpenMaintenanceAsync);
        StorageCard = new StatusCard(DisplayableText.Desktop.LibraryStorage, OpenLibraryCommand);

        StorageCard.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.ComesLater, AppColors.StatusNotInstalled, needsAttention: false);
    }

    private ICommand CreateSectionCommand(string name, DesktopSection section) =>
        CreateAsyncCommand(name, () => _sectionNavigator.ShowAsync(section));

    private async Task OpenMaintenanceAsync()
    {
        await _sectionNavigator.ShowAsync(DesktopSection.Settings);
        await _navigationService.PushAsync<LibraryMaintenanceViewModel>();
    }
}
