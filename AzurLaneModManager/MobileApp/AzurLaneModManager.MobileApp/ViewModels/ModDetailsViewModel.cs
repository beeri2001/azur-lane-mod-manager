using System.ComponentModel;
using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The details of one mod: what the catalog knows about it, its state with a button to install or uninstall it, and, when something stopped that, what the problem is.
/// When the problem is that other installed mods use the same game files, the page offers to replace them.
/// </summary>
public sealed class ModDetailsViewModel : ViewModelBase
{
    // What the install button does in a status, when it is not to install.
    private static readonly Dictionary<ModListStatus, string> InstallButtonTextsByStatus = new Dictionary<ModListStatus, string>
    {
        [ModListStatus.Installed] = DisplayableText.ModDetails.Uninstall,
        [ModListStatus.InstalledOutdated] = DisplayableText.ModDetails.Update,
        [ModListStatus.DeletedOnModServer] = DisplayableText.ModDetails.Uninstall
    };

    private readonly ModInstallActions _modInstallActions;
    private readonly INavigationService _navigationService;
    private readonly ShipOrCharacterNameFormatter _shipOrCharacterNameFormatter;
    private readonly ModCategoryNamer _categoryNamer;
    private readonly AsyncRelayCommand _toggleInstallCommand;
    private readonly AsyncRelayCommand _uninstallCommand;
    private ModListItem? _item;
    private string? _problem;
    private IReadOnlyList<Mod> _conflicts = [];
    private bool _isInTheWay;
    private string _summary = string.Empty;
    private string _description = string.Empty;
    private bool _hasDescription;
    private string _authors = string.Empty;
    private IReadOnlyList<string> _files = [];
    private string _fileCountText = string.Empty;
    private bool _isFileListOpen;
    private string _replaceText = string.Empty;

    /// <summary>
    /// The card of the mod, for its name, its preview and its status, which stay up to date while the page is open.
    /// </summary>
    public ModListItem? Item
    {
        get => _item;
        private set => SetProperty(ref _item, value);
    }

    /// <summary>
    /// The heart next to the install button, and what a change of the favourites has to say.
    /// </summary>
    public FavouritesViewModel Favourites { get; }

    /// <summary>
    /// What stopped the mod from being installed or uninstalled, or null when there is no problem.
    /// </summary>
    public string? Problem
    {
        get => _problem;
        private set
        {
            if (SetProperty(ref _problem, value))
                OnPropertyChanged(nameof(HasProblem));
        }
    }

    public bool HasProblem => _problem is not null;

    /// <summary>
    /// The line under the name: the ships, the kind of mod and the number of files.
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>
    /// The mod's description, or the text that says there is none.
    /// </summary>
    public string Description
    {
        get => _description;
        private set => SetProperty(ref _description, value);
    }

    /// <summary>
    /// Whether the mod has a description; the text that stands in for one is shown fainter.
    /// </summary>
    public bool HasDescription
    {
        get => _hasDescription;
        private set => SetProperty(ref _hasDescription, value);
    }

    public string Authors
    {
        get => _authors;
        private set => SetProperty(ref _authors, value);
    }

    /// <summary>
    /// The game files the mod replaces, shown while <see cref="IsFileListOpen"/>.
    /// </summary>
    public IReadOnlyList<string> Files
    {
        get => _files;
        private set => SetProperty(ref _files, value);
    }

    /// <summary>
    /// What the files row says: "4 game files".
    /// </summary>
    public string FileCountText
    {
        get => _fileCountText;
        private set => SetProperty(ref _fileCountText, value);
    }

    /// <summary>
    /// Whether the list of game files shows under the files row.
    /// Closed each time a mod is shown.
    /// </summary>
    public bool IsFileListOpen
    {
        get => _isFileListOpen;
        private set => SetProperty(ref _isFileListOpen, value);
    }

    /// <summary>
    /// Whether the page offers to replace what is in the way: the installed mods that replace the same game files, the modded game files no library mod has, or both.
    /// While it does, the plain install button is left out: installing needs that answer first.
    /// </summary>
    public bool CanReplace => _isInTheWay;

    public bool IsInstallButtonVisible => !_isInTheWay;

    /// <summary>
    /// "Uninstall" for an installed mod and for one the mod server no longer has, "Update" for one that changed since it was installed, "Install" for every other state.
    /// </summary>
    public string InstallButtonText => _item is null
        ? DisplayableText.ModDetails.Install
        : InstallButtonTextsByStatus.GetValueOrDefault(_item.Status, DisplayableText.ModDetails.Install);

    /// <summary>
    /// Whether the page has a separate uninstall button: for a mod whose install button installs it, but whose files may be in the game (it changed since it was
    ///  installed, its install broke, or it is no longer installed as a whole).
    /// It stays while the page offers to replace other mods, as an update that is in their way can still be taken out.
    /// </summary>
    public bool IsUninstallButtonVisible => _item is not null && _item.Status is ModListStatus.InstalledOutdated or ModListStatus.BrokenInstall or ModListStatus.NoLongerApplied;

    public string ReplaceText
    {
        get => _replaceText;
        private set => SetProperty(ref _replaceText, value);
    }

    /// <summary>
    /// Install the mod, or uninstall it when it is installed.
    /// Cannot run while the mod is being installed or uninstalled, or while Azur Lane is not installed.
    /// </summary>
    public ICommand ToggleInstallCommand => _toggleInstallCommand;

    /// <summary>
    /// Uninstall the mod, next to the install button (see <see cref="IsUninstallButtonVisible"/>).
    /// Cannot run while the mod is being installed or uninstalled, or while Azur Lane is not installed.
    /// </summary>
    public ICommand UninstallCommand => _uninstallCommand;

    /// <summary>
    /// Remove the installed mods that are in the way and install this one.
    /// </summary>
    public AsyncRelayCommand ReplaceCommand { get; }

    /// <summary>
    /// Show or hide the list of game files.
    /// </summary>
    public ICommand ToggleFileListCommand { get; }

    /// <summary>
    /// Leave the page; it has no navigation bar of its own.
    /// </summary>
    public ICommand BackCommand { get; }

    public ModDetailsViewModel(ModInstallActions modInstallActions, FavouritesViewModel favourites, INavigationService navigationService, ShipOrCharacterNameFormatter shipOrCharacterNameFormatter, ModCategoryNamer categoryNamer, IEventBus eventBus, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _modInstallActions = modInstallActions;
        Favourites = favourites;
        _navigationService = navigationService;
        _shipOrCharacterNameFormatter = shipOrCharacterNameFormatter;
        _categoryNamer = categoryNamer;

        _toggleInstallCommand = CreateAsyncCommand(DisplayableText.Actions.ModInstall.InstallOrRemove, ToggleInstallAsync, CanToggleInstall);
        _uninstallCommand = CreateAsyncCommand(DisplayableText.Actions.ModInstall.Remove, UninstallAsync, CanToggleInstall);
        ReplaceCommand = CreateAsyncCommand(DisplayableText.Actions.ModInstall.ReplaceInstalled, ReplaceAsync);
        ToggleFileListCommand = CreateCommand(DisplayableText.Actions.ModDetails.ShowGameFiles, ToggleFileList);
        BackCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.Leave, _navigationService.CloseModalAsync<ModDetailsViewModel>);

        eventBus.Subscribe<ShipsAndCharactersChanged>(OnShipsAndCharactersChanged, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Fill the page with a mod, before it is shown.
    /// <paramref name="problem"/> is null when there is none.
    /// </summary>
    public void Show(ModListItem item, ModInstallProblem? problem)
    {
        Mod mod = item.Mod;

        if (_item is not null)
            _item.PropertyChanged -= OnItemPropertyChanged;

        item.PropertyChanged += OnItemPropertyChanged;
        Item = item;
        ShowProblem(problem);
        ShowInstallButton();

        ShowSummary(mod);
        HasDescription = !string.IsNullOrWhiteSpace(mod.Description);
        Description = HasDescription ? mod.Description : DisplayableText.ModDetails.NoDescription;
        Authors = mod.Authors.Count == 0 ? DisplayableText.ModDetails.UnknownAuthors : string.Join(", ", mod.Authors);
        IEnumerable<string> query =
            from file in mod.Files
            select file.TargetPath;

        Files = query.ToList();
        FileCountText = DisplayableText.ModDetails.GameFileCount(mod.Files.Count);
        IsFileListOpen = false;
    }

    private void ShowSummary(Mod mod)
    {
        string kind = _categoryNamer.NameKind(mod.Category, mod.SubCategory);
        string shipNames = _shipOrCharacterNameFormatter.FormatNames(mod.ShipOrCharacterIds);
        Summary = DisplayableText.ModDetails.Summary(shipNames, kind, DisplayableText.Mod.FileCount(mod.Files.Count));
    }

    // New ships can name the mod's ships, which showed by id until then.
    private void OnShipsAndCharactersChanged(ShipsAndCharactersChanged change)
    {
        if (_item is not null)
            ShowSummary(_item.Mod);
    }

    // The card changes when the mod was installed or uninstalled, also from elsewhere: the button follows it.
    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(ModListItem.Status) or nameof(ModListItem.IsGameInstalled))
            ShowInstallButton();
    }

    private void ShowInstallButton()
    {
        OnPropertyChanged(nameof(InstallButtonText));
        OnPropertyChanged(nameof(IsUninstallButtonVisible));
        _toggleInstallCommand.RaiseCanExecuteChanged();
        _uninstallCommand.RaiseCanExecuteChanged();
    }

    private void ShowProblem(ModInstallProblem? problem)
    {
        Problem = problem?.Text;
        _conflicts = problem is null ? [] : problem.Conflicts;
        _isInTheWay = problem is not null && problem.IsInTheWay;
        ReplaceText = (_isInTheWay, _conflicts.Count) switch
        {
            (false, _) => string.Empty,
            (true, 0) => DisplayableText.ModDetails.InstallAnyway,
            _ => DisplayableText.ModDetails.ReplaceAndInstall(DisplayableText.Common.QuotedNames(_conflicts.Select(conflict => conflict.Name)))
        };
        OnPropertyChanged(nameof(CanReplace));
        OnPropertyChanged(nameof(IsInstallButtonVisible));
        OnPropertyChanged(nameof(IsUninstallButtonVisible));
    }

    private bool CanToggleInstall() =>
        _item is not null && _item.IsGameInstalled && _item.Status is not (ModListStatus.Installing or ModListStatus.Uninstalling);

    // What stops it shows on the page; an earlier problem is gone once the mod was installed or uninstalled.
    // A mod the mod server no longer has leaves the library once it is uninstalled, and the page with it.
    private async Task ToggleInstallAsync()
    {
        if (_item is null)
            return;

        bool isDeletedOnModServer = _item.Status == ModListStatus.DeletedOnModServer;
        ModInstallResult result = await _modInstallActions.ToggleAsync(_item);

        if (result.IsDone && isDeletedOnModServer)
        {
            await _navigationService.CloseModalAsync<ModDetailsViewModel>();
            return;
        }

        if (result.IsDone || result.Problem is not null)
            ShowProblem(result.Problem);
    }

    private async Task UninstallAsync()
    {
        if (_item is null)
            return;

        ModInstallResult result = await _modInstallActions.UninstallAsync(_item);

        if (result.IsDone || result.Problem is not null)
            ShowProblem(result.Problem);
    }

    // When the Shizuku form opened instead, the problem stays, so the user can press the button again afterwards.
    private async Task ReplaceAsync()
    {
        if (_item is null)
            return;

        ModInstallResult result = await _modInstallActions.ReplaceAndInstallAsync(_item);

        if (result.IsDone || result.Problem is not null)
            ShowProblem(result.Problem);
    }

    private void ToggleFileList() =>
        IsFileListOpen = !IsFileListOpen;
}
