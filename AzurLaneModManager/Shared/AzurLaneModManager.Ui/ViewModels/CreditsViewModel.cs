using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Credits;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The credits page: every work of others the app uses (<see cref="CreditedWorks"/>), with what it is used for, its
/// licence's full text, and a link to its website.
/// </summary>
public sealed class CreditsViewModel : ViewModelBase
{
    private static readonly Dictionary<CreditUse, string> UsesByCreditUse = new Dictionary<CreditUse, string>
    {
        [CreditUse.Icons] = DisplayableText.Credits.UseIcons,
        [CreditUse.GameFileAccess] = DisplayableText.Credits.UseGameFileAccess
    };

    private readonly ILauncher _launcher;

    public IReadOnlyList<CreditItem> Credits { get; }

    /// <summary>
    /// Back to the settings, for a page without a navigation bar of its own.
    /// </summary>
    public ICommand BackCommand { get; }

    public CreditsViewModel(
        CreditedWorks creditedWorks,
        ILauncher launcher,
        INavigationService navigationService,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _launcher = launcher;

        BackCommand = CreateAsyncCommand(DisplayableText.Actions.Credits.GoBack, navigationService.PopAsync);
        RelayCommand toggleLicenceCommand = CreateCommand<CreditItem>(DisplayableText.Actions.Credits.ShowLicence, ToggleLicence);
        AsyncRelayCommand openWebsiteCommand = CreateAsyncCommand<CreditItem>(DisplayableText.Actions.Credits.OpenWebsite, OpenWebsiteAsync);
        IEnumerable<CreditItem> query =
            from credit in creditedWorks.All
            select CreateItem(credit, toggleLicenceCommand, openWebsiteCommand);

        Credits = query.ToList();
    }

    private static CreditItem CreateItem(ThirdPartyCredit credit, RelayCommand toggleLicenceCommand, AsyncRelayCommand openWebsiteCommand)
    {
        string detail = DisplayableText.Credits.UseAndVersion(UsesByCreditUse[credit.Use], credit.Version);

        return new CreditItem(credit.Name, detail, DisplayableText.Credits.Licence(credit.LicenceName), credit.ReadLicenceText(), credit.ProjectUri, toggleLicenceCommand, openWebsiteCommand);
    }

    private static void ToggleLicence(CreditItem item) =>
        item.IsLicenceOpen = !item.IsLicenceOpen;

    // The website opens in the browser.
    private Task OpenWebsiteAsync(CreditItem item) =>
        _launcher.OpenAsync(item.ProjectUri);
}
