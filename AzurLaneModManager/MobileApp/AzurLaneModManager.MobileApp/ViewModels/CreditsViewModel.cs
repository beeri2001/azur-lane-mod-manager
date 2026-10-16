using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Credits;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The credits page: every work of others the app uses (<see cref="ThirdPartyCredits"/>), with what it is used for, its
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

    public CreditsViewModel(ILauncher launcher, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _launcher = launcher;

        RelayCommand toggleLicenceCommand = CreateCommand<CreditItem>("Showing a licence", ToggleLicence);
        AsyncRelayCommand openWebsiteCommand = CreateAsyncCommand<CreditItem>("Opening a credited work's website", OpenWebsiteAsync);
        IEnumerable<CreditItem> query =
            from credit in ThirdPartyCredits.All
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
