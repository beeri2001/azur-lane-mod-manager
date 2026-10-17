using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// One card of the mod list: a mod, and how the list shows it. When the mod changes, <see cref="Update"/> reads it again, and
/// only the properties whose value changed tell the card, so the card is never rebuilt.
/// </summary>
public sealed class ModListItem : ObservableObject
{
    private const float SubTypeTintAlpha = 0.22f;

    // What the card shows while something is being done to the mod, in place of its status; an activity that is not here
    // shows the status (or, for the quiet check, nothing).
    private static readonly Dictionary<ModInstallActivity, string> TextsByActivity = new Dictionary<ModInstallActivity, string>
    {
        [ModInstallActivity.CleaningUp] = DisplayableText.Mod.StatusCleaningUp
    };

    private readonly ModSearch _modSearch;
    private string _name = string.Empty;
    private string _category = string.Empty;
    private string? _subCategory;
    private string _initial = string.Empty;
    private Color _placeholderColor = Colors.Transparent;
    private string _subtitle = string.Empty;
    private string _statusText = string.Empty;
    private Color _statusColor = Colors.Transparent;
    private string _describedStatusText = string.Empty;
    private Color _describedStatusColor = Colors.Transparent;
    private ModInstallActivity _activity = ModInstallActivity.None;
    private bool _isStatusVisible = true;
    private ModListStatus _status;
    private string? _previewPath;
    private Color _subTypeTint = Colors.Transparent;
    private string _searchText = string.Empty;
    private bool _isGameInstalled = true;
    private bool _isInstallStateUnknown;

    /// <summary>
    /// The mod this card shows, as of the last <see cref="Update"/>.
    /// </summary>
    public Mod Mod { get; private set; }

    /// <summary>
    /// The mod's id, which never changes and tells a reload which card is which.
    /// </summary>
    public Guid Id => Mod.Id;

    /// <summary>
    /// Tapping the card runs this. Each card has its own instance, so installing or removing this mod cannot be started
    /// again while it runs, without blocking any other card. Does nothing while <see cref="IsGameInstalled"/> is false.
    /// </summary>
    public AsyncRelayCommand CardTapCommand { get; }

    /// <summary>
    /// The card's small button runs this with the card as its parameter, to open the mod's details.
    /// </summary>
    public ICommand OpenDetailsCommand { get; }

    /// <summary>
    /// Whether Azur Lane is installed, as of the last <see cref="SetGameInstalled"/>. The card fades and stops reacting
    /// to taps while it is not - the home page already says why (see <see cref="MainViewModel.GameButtonText"/>).
    /// </summary>
    public bool IsGameInstalled
    {
        get => _isGameInstalled;
        private set => SetProperty(ref _isGameInstalled, value);
    }

    public string Name
    {
        get => _name;
        private set => SetProperty(ref _name, value);
    }

    public string Category
    {
        get => _category;
        private set => SetProperty(ref _category, value);
    }

    public string? SubCategory
    {
        get => _subCategory;
        private set => SetProperty(ref _subCategory, value);
    }

    /// <summary>
    /// The first letter of the name, shown on the card until the mod's preview image is available.
    /// </summary>
    public string Initial
    {
        get => _initial;
        private set => SetProperty(ref _initial, value);
    }

    public Color PlaceholderColor
    {
        get => _placeholderColor;
        private set => SetProperty(ref _placeholderColor, value);
    }

    public string Subtitle
    {
        get => _subtitle;
        private set => SetProperty(ref _subtitle, value);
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
    /// Whether the status chip shows. Hidden while <see cref="ModInstallActivity.Checking"/> runs, since that is the
    /// library's own quiet check rather than something the user asked to watch; shown for everything else, including an
    /// install or removal the user asked for.
    /// </summary>
    public bool IsStatusVisible
    {
        get => _isStatusVisible;
        private set => SetProperty(ref _isStatusVisible, value);
    }

    /// <summary>
    /// The file with the mod's preview image, or null when the mod has none on this phone (yet).
    /// </summary>
    public string? PreviewPath
    {
        get => _previewPath;
        private set
        {
            if (!SetProperty(ref _previewPath, value))
                return;

            OnPropertyChanged(nameof(HasPreview));
            OnPropertyChanged(nameof(HasPlaceholder));
        }
    }

    public bool HasPreview => _previewPath is not null;

    /// <summary>
    /// Whether the card shows the letter placeholder, which it does until the mod's preview image is on the phone.
    /// </summary>
    public bool HasPlaceholder => _previewPath is null;

    /// <summary>
    /// A faint tint of the subtype's colour for the text area of the card; see-through when the mod has no subtype or is static.
    /// </summary>
    public Color SubTypeTint
    {
        get => _subTypeTint;
        private set => SetProperty(ref _subTypeTint, value);
    }

    /// <summary>
    /// The text the search box looks in (see <see cref="ModSearch"/>).
    /// </summary>
    public string SearchText
    {
        get => _searchText;
        private set => SetProperty(ref _searchText, value);
    }

    /// <summary>
    /// Whether every file of the mod is on this phone, as of the last <see cref="Update"/>. A mod that is not cannot be installed.
    /// </summary>
    public bool IsFullySynced { get; private set; }

    public ModListItem(Mod mod, string? previewPath, bool isFullySynced, AsyncRelayCommand cardTapCommand, ICommand openDetailsCommand, ModSearch modSearch)
    {
        Mod = mod;
        CardTapCommand = cardTapCommand;
        OpenDetailsCommand = openDetailsCommand;
        _modSearch = modSearch;

        Update(mod, previewPath, isFullySynced);
    }

    /// <summary>
    /// Show what <see cref="ModInstaller"/> is doing to the mod right now, in place of its status, or the status again once
    /// it is back to <see cref="ModInstallActivity.None"/>.
    /// </summary>
    public void SetActivity(ModInstallActivity activity)
    {
        _activity = activity;
        ShowStatus();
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
    /// Tell the card whether the last check of the installed mods could not reach the game's files: while it could not,
    /// the card shows <see cref="ModListStatus.Unknown"/> instead of the mod's state.
    /// </summary>
    public void SetInstallStateUnknown(bool isInstallStateUnknown)
    {
        if (_isInstallStateUnknown == isInstallStateUnknown)
            return;

        _isInstallStateUnknown = isInstallStateUnknown;
        ShowDescribedStatus();
    }

    /// <summary>
    /// Show the mod as it is now (the same mod, read again), its preview image, which is null when it is not on this phone, and
    /// whether all of its files are on this phone.
    /// </summary>
    public void Update(Mod mod, string? previewPath, bool isFullySynced)
    {
        Mod = mod;
        IsFullySynced = isFullySynced;
        Name = mod.Name;
        Category = mod.Category;
        SubCategory = mod.SubCategory;
        Initial = mod.Name.Length > 0 ? mod.Name[..1].ToUpperInvariant() : DisplayableText.Mod.UnknownInitial;
        // Until the mod has a preview image the card shows a coloured placeholder; the colour follows from the name,
        // so a mod always gets the same one.
        PlaceholderColor = AppColors.PlaceholderFor(mod.Name);
        Subtitle = DescribeMod(mod);
        ShowDescribedStatus();
        PreviewPath = previewPath;
        // Static skins are the plain case, so their cards look like every card without a subtype.
        SubTypeTint = string.IsNullOrEmpty(mod.SubCategory) || (SkinSubTypes.TryParse(mod.SubCategory, out SkinSubType knownSubType) && knownSubType == SkinSubType.Static)
            ? Colors.Transparent
            : AppColors.ForSubType(mod.SubCategory).WithAlpha(SubTypeTintAlpha);
        SearchText = _modSearch.BuildSearchText(mod);
    }

    // The status follows from the mod's install state, unless the last check could not reach the game's files.
    private void ShowDescribedStatus()
    {
        (ModListStatus status, string statusText) = _isInstallStateUnknown
            ? (ModListStatus.Unknown, ModListStatus.Unknown.ToLabel())
            : DescribeStatus(Mod.InstallState, IsFullySynced);

        Status = status;
        _describedStatusText = statusText;
        _describedStatusColor = status.ToColor();
        ShowStatus();
    }

    // While something is being done to the mod the chip says what, in the colour of "pending" - except the library's own quiet
    // check, which shows nothing rather than a chip that would flash on every open.
    private void ShowStatus()
    {
        string? activityText = TextsByActivity.GetValueOrDefault(_activity);

        IsStatusVisible = _activity != ModInstallActivity.Checking;
        StatusText = activityText ?? _describedStatusText;
        StatusColor = activityText is null ? _describedStatusColor : AppColors.StatusPending;
    }

    private static string DescribeMod(Mod mod)
    {
        string kind = string.IsNullOrEmpty(mod.SubCategory) ? mod.Category : mod.SubCategory;
        string subject = string.IsNullOrEmpty(mod.CharacterOrShip) ? kind : DisplayableText.Mod.Subject(mod.CharacterOrShip, kind);

        return DisplayableText.Mod.CardSubtitle(subject, DisplayableText.Mod.FileCount(mod.Files.Count));
    }

    private static (ModListStatus Status, string Text) DescribeStatus(ModInstallState? installState, bool isFullySynced)
    {
        // A mod that is not installed and cannot be yet is a sync matter, not an install one. An installed mod stays installed
        // whatever the phone's own copy looks like.
        bool isInstalled = installState is not null && installState.Status != ModInstallStatus.NotInstalled;
        if (!isFullySynced && !isInstalled)
            return (ModListStatus.NotFullySynced, ModListStatus.NotFullySynced.ToLabel());

        if (installState is null)
            return (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());

        if (installState.Status == ModInstallStatus.Installing)
            return (ModListStatus.Installing, ModListStatus.Installing.ToLabel());

        if (installState.Status == ModInstallStatus.Uninstalling)
            return (ModListStatus.Uninstalling, ModListStatus.Uninstalling.ToLabel());

        // These two need the user's attention, so they show even when the mod is also waiting to be applied.
        if (installState.Status == ModInstallStatus.BrokenInstall)
            return (ModListStatus.BrokenInstall, ModListStatus.BrokenInstall.ToLabel());

        if (installState.Status == ModInstallStatus.NoLongerApplied)
            return (ModListStatus.NoLongerApplied, ModListStatus.NoLongerApplied.ToLabel());

        return installState.Status == ModInstallStatus.Installed
            ? (ModListStatus.Installed, ModListStatus.Installed.ToLabel())
            : (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());
    }
}
