using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// One card of the mod list: a mod, and how the list shows it, with its install status.
/// When the mod changes, <see cref="Update"/> reads it again, and only the properties whose value changed tell the card, so the card is never rebuilt.
/// </summary>
public sealed class ModListItem : ObservableObject
{
    // What the card shows while something is being done to the mod, in place of its status; an activity that is not here shows the status (or, for the quiet check, nothing).
    private static readonly Dictionary<ModInstallActivity, string> TextsByActivity = new Dictionary<ModInstallActivity, string>
    {
        [ModInstallActivity.CleaningUp] = DisplayableText.Mod.StatusCleaningUp
    };

    private string _statusText = string.Empty;
    private Color _statusColor = Colors.Transparent;
    private string _describedStatusText = string.Empty;
    private Color _describedStatusColor = Colors.Transparent;
    private ModInstallActivity _activity = ModInstallActivity.None;
    private bool _isStatusVisible = true;
    private ModListStatus _status;
    private string? _previewPath;
    // The file the card shows: the card image, or the whole preview of a mod that has none yet.
    private string? _cardPicturePath;
    private bool _isGameInstalled = true;
    private bool _isInstallStateUnknown;

    /// <summary>
    /// What every mod card shows: the preview, the name and the line under it.
    /// </summary>
    public ModCard Card { get; }

    /// <summary>
    /// The mod this card shows, as of the last <see cref="Update"/>.
    /// </summary>
    public Mod Mod => Card.Mod;

    /// <summary>
    /// The mod's id, which never changes and tells a reload which card is which.
    /// </summary>
    public Guid Id => Card.Id;

    /// <summary>
    /// Tapping the card runs this.
    /// Each card has its own instance, so installing or removing this mod cannot be started again while it runs, without blocking any other card.
    /// Does nothing while <see cref="IsGameInstalled"/> is false, or while <see cref="IsBeingChecked"/> is true.
    /// </summary>
    public AsyncRelayCommand CardTapCommand { get; }

    /// <summary>
    /// Whether the library's check of the installed mods (<see cref="ModInstallActivity.Checking"/>) has yet to finish with this mod.
    /// Until it has, the stored state may be about to change, and the chip that says which way a tap goes is hidden, so the card does not react to taps.
    /// </summary>
    public bool IsBeingChecked =>
        _activity == ModInstallActivity.Checking;

    /// <summary>
    /// The card's small button runs this with the card as its parameter, to open the mod's details.
    /// </summary>
    public ICommand OpenDetailsCommand { get; }

    /// <summary>
    /// Whether Azur Lane is installed, as of the last <see cref="SetGameInstalled"/>.
    /// The card fades and stops reacting to taps while it is not - the home page already says why (see <see cref="MainViewModel.GameButtonText"/>).
    /// </summary>
    public bool IsGameInstalled
    {
        get => _isGameInstalled;
        private set => SetProperty(ref _isGameInstalled, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public Color StatusColor
    {
        get => _statusColor;
        private set => SetProperty(ref _statusColor, value);
    }

    public ModListStatus Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    /// <summary>
    /// Whether the status chip shows.
    /// Hidden while <see cref="ModInstallActivity.Checking"/> runs, since that is the library's own quiet check rather than something the user asked to watch; shown
    ///  for everything else, including an install or removal the user asked for.
    /// </summary>
    public bool IsStatusVisible
    {
        get => _isStatusVisible;
        private set => SetProperty(ref _isStatusVisible, value);
    }

    /// <summary>
    /// The file with the mod's whole preview image, or null when the mod has none on this phone (yet).
    /// The details page shows it; the card shows the mod's card image instead, when it has one.
    /// </summary>
    public string? PreviewPath
    {
        get => _previewPath;
        private set => SetProperty(ref _previewPath, value);
    }

    /// <summary>
    /// Whether every file of the mod is on this phone, as of the last <see cref="Update"/>.
    /// A mod that is not cannot be installed.
    /// </summary>
    public bool IsFullySynced { get; private set; }

    public ModListItem(Mod mod, string? previewPath, string? cardImagePath, bool isFullySynced, AsyncRelayCommand cardTapCommand, ICommand openDetailsCommand, ModSearch modSearch, ShipOrCharacterNameFormatter shipOrCharacterNameFormatter, ModCategoryNamer categoryNamer)
    {
        CardTapCommand = cardTapCommand;
        OpenDetailsCommand = openDetailsCommand;

        Card = new ModCard(mod, modSearch, shipOrCharacterNameFormatter, categoryNamer);
        Update(mod, previewPath, cardImagePath, isFullySynced);
    }

    /// <summary>
    /// Whether the state filter shows this card for <paramref name="status"/>: the status the card has, or <see cref="ModListStatus.Installed"/> for every
    ///  mod that is installed.
    /// An installed mod that has an update, or that was deleted on the mod server, says so on its card, but it is in the game all the same, and the home page counts it.
    /// A card that says its state is not known is not shown for it.
    /// </summary>
    public bool HasStatus(ModListStatus status)
    {
        if (Status == status)
            return true;

        return status == ModListStatus.Installed
            && Status != ModListStatus.Unknown
            && Mod.InstallState is not null
            && Mod.InstallState.Status == ModInstallStatus.Installed;
    }

    /// <summary>
    /// Show the names of the mod's ships as the app knows them now.
    /// </summary>
    public void ShowShips() =>
        Card.Update(Card.Mod);

    /// <summary>
    /// Show what <see cref="ModInstaller"/> is doing to the mod right now, in place of its status, or the status again once it is back to
    ///  <see cref="ModInstallActivity.None"/>.
    /// </summary>
    public void SetActivity(ModInstallActivity activity)
    {
        bool wasBeingChecked = IsBeingChecked;

        _activity = activity;
        ShowStatus();

        if (IsBeingChecked != wasBeingChecked)
            CardTapCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Tell the card whether Azur Lane is installed, checked each time the list loads.
    /// </summary>
    public void SetGameInstalled(bool isGameInstalled)
    {
        if (IsGameInstalled == isGameInstalled)
            return;

        IsGameInstalled = isGameInstalled;
        CardTapCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Tell the card whether the last check of the installed mods could not reach the game's files: while it could not, the card shows
    ///  <see cref="ModListStatus.Unknown"/> instead of the mod's state.
    /// </summary>
    public void SetInstallStateUnknown(bool isInstallStateUnknown)
    {
        if (_isInstallStateUnknown == isInstallStateUnknown)
            return;

        _isInstallStateUnknown = isInstallStateUnknown;
        ShowDescribedStatus();
    }

    /// <summary>
    /// Show the mod as it is now (the same mod, read again) with its ships' names as the app knows them, its preview image and its card image, each null
    ///  when it is not on this phone, and whether all of its files are on this phone.
    /// </summary>
    public void Update(Mod mod, string? previewPath, string? cardImagePath, bool isFullySynced)
    {
        Card.Update(mod);
        IsFullySynced = isFullySynced;
        ShowDescribedStatus();
        PreviewPath = previewPath;

        // The card image is the card's part of the preview already; while there is none, the card shows the whole preview, filled and centred.
        string? cardPicturePath = cardImagePath ?? previewPath;
        if (cardPicturePath == _cardPicturePath)
            return;

        _cardPicturePath = cardPicturePath;
        Card.ShowPreview(cardPicturePath is null ? null : ImageSource.FromFile(cardPicturePath));
    }

    /// <summary>
    /// Show the mod as it is now as <see cref="Update"/> does, but keep the pictures, and whether its files are on this phone, as they were.
    /// For a mod the mod server no longer has: nothing new comes in for it, and its directory is deleted just before its card goes.
    /// </summary>
    public void UpdateState(Mod mod)
    {
        Card.Update(mod);
        ShowDescribedStatus();
    }

    // The status follows from the mod's install state, unless the last check could not reach the game's files.
    private void ShowDescribedStatus()
    {
        (ModListStatus status, string statusText) = _isInstallStateUnknown
            ? (ModListStatus.Unknown, ModListStatus.Unknown.ToLabel())
            : DescribeStatus(Mod, IsFullySynced);

        Status = status;
        _describedStatusText = statusText;
        _describedStatusColor = status.ToColor();
        ShowStatus();
    }

    // While something is being done to the mod the chip says what, in the colour of "pending" - except the library's own quiet check, which shows nothing rather than
    //  a chip that would flash on every open.
    private void ShowStatus()
    {
        string? activityText = TextsByActivity.GetValueOrDefault(_activity);

        IsStatusVisible = _activity != ModInstallActivity.Checking;
        StatusText = activityText ?? _describedStatusText;
        StatusColor = activityText is null ? _describedStatusColor : AppColors.StatusPending;
    }

    private static (ModListStatus Status, string Text) DescribeStatus(Mod mod, bool isFullySynced)
    {
        ModInstallState? installState = mod.InstallState;

        // A mod that is not installed and cannot be yet is a sync matter, not an install one.
        // An installed mod stays installed whatever the phone's own copy looks like.
        bool isInstalled = installState is not null && installState.Status != ModInstallStatus.NotInstalled;
        if (!isFullySynced && !isInstalled)
            return (ModListStatus.NotFullySynced, ModListStatus.NotFullySynced.ToLabel());

        if (installState is null)
            return (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());

        if (installState.Status == ModInstallStatus.Installing)
            return (ModListStatus.Installing, ModListStatus.Installing.ToLabel());

        if (installState.Status == ModInstallStatus.Uninstalling)
            return (ModListStatus.Uninstalling, ModListStatus.Uninstalling.ToLabel());

        // Whatever else its state, uninstalling is all that is left for it.
        if (installState.IsDeletedOnModServer)
            return (ModListStatus.DeletedOnModServer, ModListStatus.DeletedOnModServer.ToLabel());

        // These two need the user's attention, so they show even when the mod is also waiting to be applied.
        if (installState.Status == ModInstallStatus.BrokenInstall)
            return (ModListStatus.BrokenInstall, ModListStatus.BrokenInstall.ToLabel());

        if (installState.Status == ModInstallStatus.NoLongerApplied)
            return (ModListStatus.NoLongerApplied, ModListStatus.NoLongerApplied.ToLabel());

        if (installState.IsOutdatedFor(mod.Files))
            return (ModListStatus.InstalledOutdated, ModListStatus.InstalledOutdated.ToLabel());

        return installState.Status == ModInstallStatus.Installed
            ? (ModListStatus.Installed, ModListStatus.Installed.ToLabel())
            : (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());
    }
}
