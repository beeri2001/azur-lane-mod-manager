using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The home page's card of the favourites: how many of them are installed, and the buttons that install or uninstall them all.
/// Nothing is asked first; what could not be done is said on the card afterwards.
/// </summary>
public sealed class FavouritesInstallViewModel : ViewModelBase
{
    private readonly ModGroupService _modGroupService;
    private readonly ModGroupInstaller _modGroupInstaller;
    private readonly ModCatalogStore _modCatalogStore;
    // One refresh at a time: one that read the catalog earlier must not show its count last.
    private readonly SemaphoreSlim _refreshLock = new SemaphoreSlim(1, 1);
    private readonly AsyncRelayCommand _installAllCommand;
    private readonly AsyncRelayCommand _uninstallAllCommand;
    private string _title = string.Empty;
    private string _countText = string.Empty;
    private string _resultText = string.Empty;
    private string _installAllText = DisplayableText.ModGroups.Install;
    private string _uninstallAllText = DisplayableText.ModGroups.Uninstall;
    private bool _isVisible;
    private bool _hasFavourites;
    private bool _needsInstall;
    private bool _needsUninstall;
    private bool _isInstallShown;
    private bool _isUninstallShown;
    private bool _isRunning;

    /// <summary>
    /// Whether the card shows: not before the app knows the favourites.
    /// </summary>
    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    /// <summary>
    /// The group's name.
    /// </summary>
    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    /// <summary>
    /// "9 of 12 installed", or how to add favourites while there are none.
    /// </summary>
    public string CountText
    {
        get => _countText;
        private set => SetProperty(ref _countText, value);
    }

    /// <summary>
    /// Whether there are any favourites, so there is something to install or uninstall.
    /// </summary>
    public bool HasFavourites
    {
        get => _hasFavourites;
        private set => SetProperty(ref _hasFavourites, value);
    }

    /// <summary>
    /// What the last install or uninstall of the favourites could not do, with the mods it left out; empty when everything went well, as <see cref="CountText"/> says that.
    /// </summary>
    public string ResultText
    {
        get => _resultText;
        private set
        {
            if (SetProperty(ref _resultText, value))
                OnPropertyChanged(nameof(HasResult));
        }
    }

    public bool HasResult => _resultText.Length > 0;

    public string InstallAllText
    {
        get => _installAllText;
        private set => SetProperty(ref _installAllText, value);
    }

    public string UninstallAllText
    {
        get => _uninstallAllText;
        private set => SetProperty(ref _uninstallAllText, value);
    }

    /// <summary>
    /// Whether the install button shows: not while every favourite is installed as it is now.
    /// Both buttons stay as they are while the favourites are being installed or uninstalled.
    /// </summary>
    public bool IsInstallShown
    {
        get => _isInstallShown;
        private set => SetProperty(ref _isInstallShown, value);
    }

    /// <summary>
    /// Whether the uninstall button shows: not while no favourite may be in the game.
    /// </summary>
    public bool IsUninstallShown
    {
        get => _isUninstallShown;
        private set => SetProperty(ref _isUninstallShown, value);
    }

    /// <summary>
    /// Install every favourite that is not installed as it is now.
    /// Cannot run while there is none, or while the favourites are being installed or uninstalled.
    /// </summary>
    public ICommand InstallAllCommand => _installAllCommand;

    /// <summary>
    /// Uninstall every favourite that may be in the game.
    /// Cannot run while there is none, or while the favourites are being installed or uninstalled.
    /// </summary>
    public ICommand UninstallAllCommand => _uninstallAllCommand;

    public FavouritesInstallViewModel(ModGroupService modGroupService, ModGroupInstaller modGroupInstaller, ModCatalogStore modCatalogStore, IEventBus eventBus, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _modGroupService = modGroupService;
        _modGroupInstaller = modGroupInstaller;
        _modCatalogStore = modCatalogStore;

        _installAllCommand = CreateAsyncCommand(DisplayableText.Actions.ModGroups.Install, InstallAllAsync, () => _needsInstall && !_isRunning);
        _uninstallAllCommand = CreateAsyncCommand(DisplayableText.Actions.ModGroups.Uninstall, UninstallAllAsync, () => _needsUninstall && !_isRunning);

        // The view model lives as long as the app, so the subscriptions are never removed.
        // A sync that changed the mods reads the groups again too.
        eventBus.Subscribe<ModGroupsChanged>(_ => RefreshAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ModInstallStateChanged>(_ => RefreshAsync(), EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Read again how many of the favourites are installed.
    /// </summary>
    public async Task RefreshAsync()
    {
        await _refreshLock.WaitAsync();
        try
        {
            await ReadAndShowAsync();
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    /// <summary>
    /// Take the last result off the card, for when the user leaves the page it showed on: it is old news when they come back.
    /// One that comes while the page is away stays until it was seen.
    /// </summary>
    public void ClearResult() =>
        ResultText = string.Empty;

    private async Task ReadAndShowAsync()
    {
        ModGroup? favourites = _modGroupService.Favourites;
        IsVisible = favourites is not null;
        if (favourites is null)
            return;

        List<Mod> mods = await Task.Run(() => ReadModsAsync(favourites));
        int installedCount = mods.Count(mod => mod.InstallState is not null && mod.InstallState.Status == ModInstallStatus.Installed);

        Title = favourites.Name;
        HasFavourites = mods.Count > 0;
        CountText = mods.Count == 0 ? DisplayableText.ModGroups.NoFavourites : DisplayableText.ModGroups.InstalledCount(installedCount, mods.Count);
        _needsInstall = mods.Any(_modGroupInstaller.NeedsInstall);
        _needsUninstall = mods.Any(_modGroupInstaller.NeedsUninstall);
        ShowButtons();
    }

    private async Task<List<Mod>> ReadModsAsync(ModGroup group)
    {
        HashSet<Guid> memberIds = group.Members.Select(member => member.ModId).ToHashSet();
        IReadOnlyList<Mod> catalogMods = await _modCatalogStore.GetModsAsync();
        IEnumerable<Mod> query =
            from mod in catalogMods
            where memberIds.Contains(mod.Id)
            select mod;

        return query.ToList();
    }

    private async Task InstallAllAsync()
    {
        InstallAllText = DisplayableText.ModGroups.Installing;
        try
        {
            await RunAsync(modIds => _modGroupInstaller.InstallAllAsync(modIds), DescribeInstall);
        }
        finally
        {
            InstallAllText = DisplayableText.ModGroups.Install;
        }
    }

    private async Task UninstallAllAsync()
    {
        UninstallAllText = DisplayableText.ModGroups.Uninstalling;
        try
        {
            await RunAsync(modIds => _modGroupInstaller.UninstallAllAsync(modIds), DescribeUninstall);
        }
        finally
        {
            UninstallAllText = DisplayableText.ModGroups.Uninstall;
        }
    }

    // Reads and writes the game's files, which must not happen on the main thread.
    private async Task RunAsync(Func<IReadOnlyList<Guid>, Task<ModGroupInstallResult>> changeAllAsync, Func<ModGroupInstallResult, string> describe)
    {
        ModGroup? favourites = _modGroupService.Favourites;
        if (favourites is null)
            return;

        List<Guid> modIds = favourites.Members.Select(member => member.ModId).ToList();
        _isRunning = true;
        ResultText = string.Empty;
        ShowButtons();
        try
        {
            ModGroupInstallResult result = await Task.Run(() => changeAllAsync(modIds));
            ResultText = describe(result);
        }
        catch (Exception exception) when (exception is RequiresAzurLaneInstalledException or RequiresAzurLaneClosedException)
        {
            ResultText = ModInstallExceptionMessages.Map.Describe(exception);
        }
        finally
        {
            await EndRunAsync();
        }
    }

    // The buttons follow what the run changed, so that is read first: the pressed button would come back until then.
    private async Task EndRunAsync()
    {
        try
        {
            await RefreshAsync();
        }
        finally
        {
            _isRunning = false;
            ShowButtons();
        }
    }

    private static string DescribeInstall(ModGroupInstallResult result)
    {
        List<string> lines = [];
        if (result.SkippedMods.Count > 0)
            lines.Add(DisplayableText.ModGroups.Skipped(GetNames(result.SkippedMods)));
        if (result.NotFullySyncedMods.Count > 0)
            lines.Add(DisplayableText.ModGroups.NotFullySynced(GetNames(result.NotFullySyncedMods)));
        if (result.FailedMods.Count > 0)
            lines.Add(DisplayableText.ModGroups.InstallFailed(GetNames(result.FailedMods)));

        return string.Join("\n", lines);
    }

    private static string DescribeUninstall(ModGroupInstallResult result) =>
        result.FailedMods.Count == 0 ? string.Empty : DisplayableText.ModGroups.UninstallFailed(GetNames(result.FailedMods));

    private static List<string> GetNames(IReadOnlyList<Mod> mods) =>
        mods.Select(mod => mod.Name).ToList();

    // Each mod that is done is counted at once, but the buttons only change at the end: the pressed one would go before its work is done.
    private void ShowButtons()
    {
        if (!_isRunning)
        {
            IsInstallShown = _needsInstall;
            IsUninstallShown = _needsUninstall;
        }

        _installAllCommand.RaiseCanExecuteChanged();
        _uninstallAllCommand.RaiseCanExecuteChanged();
    }
}
