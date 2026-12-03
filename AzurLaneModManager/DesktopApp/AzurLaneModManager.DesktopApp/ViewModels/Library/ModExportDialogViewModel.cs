using System.Text;
using System.Windows.Input;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ModExport;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// The export's dialog over the library (<see cref="Open"/>): what is exported, the mod pack's name for several mods, where to save, and what is written there.
/// Export closes it and runs the export (<see cref="ModExportService"/>), whose progress shows in the progress window; how it ended is said in a message afterwards.
/// The place an export is saved to is remembered (<see cref="Setting.ExportDirectory"/>) for the next one, also after a restart.
/// </summary>
public sealed class ModExportDialogViewModel : ViewModelBase
{
    private const string Indent = "  ";
    // Windows' own separator, as in the place to save to on the tree's first line.
    private const string DirectorySuffix = @"\";
    private const string DownloadsDirectoryName = "Downloads";

    private readonly ModExportService _modExportService;
    private readonly ModDirectoryLayout _modDirectoryLayout;
    private readonly DesktopApiDiscovery _discovery;
    private readonly PathPicker _pathPicker;
    private readonly DirectoryOpener _directoryOpener;
    private readonly IDialogService _dialogService;
    private readonly ISettingsStore _settingsStore;
    private readonly AsyncRelayCommand _exportCommand;
    private IReadOnlyList<Mod> _mods = [];
    private bool _isOpen;
    private string _modPackName = string.Empty;
    private string _destinationDirectory;
    private string? _problemText;
    // From Export until the message how the export ended is closed: another export waits for it.
    private bool _isExporting;

    /// <summary>
    /// Whether the dialog shows.
    /// </summary>
    public bool IsOpen
    {
        get => _isOpen;
        private set => SetProperty(ref _isOpen, value);
    }

    /// <summary>
    /// "Export Belfast · Maid", or "Export 3 mods as a mod pack".
    /// </summary>
    public string Title => _mods.Count == 0 ? string.Empty : DisplayableText.Export.Title(_mods.Count, _mods[0].Name);

    /// <summary>
    /// Whether several mods are exported, as a mod pack that needs a name.
    /// </summary>
    public bool IsModPack => _mods.Count > 1;

    public string ModPackName
    {
        get => _modPackName;
        set
        {
            if (SetProperty(ref _modPackName, value))
                Check();
        }
    }

    /// <summary>
    /// Where the export is saved, typed or chosen with <see cref="BrowseCommand"/>.
    /// </summary>
    public string DestinationDirectory
    {
        get => _destinationDirectory;
        set
        {
            if (SetProperty(ref _destinationDirectory, value))
                Check();
        }
    }

    /// <summary>
    /// The directories and files the export writes, as a tree.
    /// </summary>
    public string WrittenText { get; private set; } = string.Empty;

    /// <summary>
    /// Why the export cannot start (another export is running, the place is not there, the export's directory is), or null.
    /// </summary>
    public string? ProblemText
    {
        get => _problemText;
        private set
        {
            if (SetProperty(ref _problemText, value))
                OnPropertyChanged(nameof(HasProblem));
        }
    }

    public bool HasProblem => _problemText is not null;

    /// <summary>
    /// Whether Export can be used: a place to save to, a mod pack's name for several mods, and nothing in the way.
    /// </summary>
    public bool CanExport => _mods.Count > 0 && _destinationDirectory.Trim().Length > 0 && (!IsModPack || _modPackName.Trim().Length > 0) && !HasProblem;

    /// <summary>
    /// Choose the place to save to with Windows' directory picker.
    /// </summary>
    public ICommand BrowseCommand { get; }

    public ICommand CancelCommand { get; }

    /// <summary>
    /// Close the dialog and export the mods.
    /// </summary>
    public ICommand ExportCommand => _exportCommand;

    public ModExportDialogViewModel(
        ModExportService modExportService,
        ModDirectoryLayout modDirectoryLayout,
        DesktopApiDiscovery discovery,
        PathPicker pathPicker,
        DirectoryOpener directoryOpener,
        IDialogService dialogService,
        ISettingsStore settingsStore,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _modExportService = modExportService;
        _modDirectoryLayout = modDirectoryLayout;
        _discovery = discovery;
        _pathPicker = pathPicker;
        _directoryOpener = directoryOpener;
        _dialogService = dialogService;
        _settingsStore = settingsStore;

        // Before the first export, the user's Downloads directory.
        _destinationDirectory = _settingsStore.Read(Setting.ExportDirectory)
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), DownloadsDirectoryName);
        BrowseCommand = CreateAsyncCommand(DisplayableText.Actions.Export.ChooseDestination, BrowseAsync);
        CancelCommand = CreateCommand(DisplayableText.Actions.Export.Cancel, () => IsOpen = false);
        _exportCommand = CreateAsyncCommand(DisplayableText.Actions.Export.ExportMods, ExportAsync, () => CanExport);
    }

    /// <summary>
    /// Show the dialog for exporting <paramref name="mods"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Not called on the main thread.</exception>
    public void Open(IReadOnlyList<Mod> mods)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        _mods = mods;
        _modPackName = string.Empty;

        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsModPack));
        OnPropertyChanged(nameof(ModPackName));
        Check();
        IsOpen = true;
    }

    // The tree, the problem and whether Export can be used follow the name and the place.
    private void Check()
    {
        string destinationDirectory = _destinationDirectory.Trim();
        string modPackName = GetModPackName();
        if (_isExporting)
            ProblemText = DisplayableText.Export.ExportRunning;
        else if (destinationDirectory.Length == 0 || _mods.Count == 0)
            ProblemText = null;
        else
            ProblemText = _modExportService.FindRefusal(_mods, destinationDirectory, modPackName) switch
            {
                ModExportStatus.DirectoryUnwritable => DisplayableText.Export.DestinationMissing,
                ModExportStatus.DirectoryExists => DisplayableText.Export.DirectoryExists(_modExportService.GetExportDirectory(_mods, destinationDirectory, modPackName)),
                _ => null
            };

        WrittenText = FormatWritten(destinationDirectory, modPackName);
        OnPropertyChanged(nameof(WrittenText));
        OnPropertyChanged(nameof(CanExport));
        _exportCommand.RaiseCanExecuteChanged();
    }

    // The mod pack's name as typed; before one is typed, the tree shows the placeholder's.
    private string GetModPackName() =>
        _modPackName.Trim().Length > 0 ? _modPackName.Trim() : DisplayableText.Export.ModPackNamePlaceholder;

    // The place to save to, and in it each mod's directory with everything in it; without a place yet, the tree starts at the export's directory.
    private string FormatWritten(string destinationDirectory, string modPackName)
    {
        if (_mods.Count == 0)
            return string.Empty;

        StringBuilder text = new StringBuilder();
        string indent = string.Empty;
        if (destinationDirectory.Length > 0)
        {
            text.AppendLine(Path.TrimEndingDirectorySeparator(destinationDirectory) + DirectorySuffix);
            indent = Indent;
        }

        if (IsModPack)
        {
            text.AppendLine(indent + _modDirectoryLayout.GetSafeName(modPackName) + DirectorySuffix);
            IReadOnlyList<string> directoryNames = _modExportService.GetModDirectoryNames(_mods);
            for (int index = 0; index < _mods.Count; index++)
                AppendMod(text, _mods[index], directoryNames[index], indent + Indent);
        }
        else
        {
            AppendMod(text, _mods[0], _modDirectoryLayout.GetSafeName(_mods[0].Name), indent);
        }

        return text.ToString().TrimEnd();
    }

    // The mod's directory with everything in it: its game files in their directories, its additional files in theirs, its metadata file and its preview.
    // A path the layout does not take is left out; the export reports that mod as not written.
    private void AppendMod(StringBuilder text, Mod mod, string directoryName, string indent)
    {
        TreeDirectory modDirectory = new TreeDirectory();
        foreach (ModFile file in mod.Files)
        {
            string? relativePath = FindRelativePath(_modDirectoryLayout.GetRelativeFilePath, file.TargetPath);
            if (relativePath is not null)
                modDirectory.AddFile(relativePath);
        }

        foreach (ModUnusedFile file in mod.UnusedFiles)
        {
            string? relativePath = FindRelativePath(_modDirectoryLayout.GetRelativeUnusedFilePath, file.Path);
            if (relativePath is not null)
                modDirectory.AddFile(relativePath);
        }

        modDirectory.AddFile(ModMetadataFile.FileName);
        if (mod.HasPreviewImage)
            modDirectory.AddFile(DisplayableText.Export.Preview);

        text.AppendLine(indent + directoryName + DirectorySuffix);
        AppendDirectory(text, modDirectory, indent + Indent);
    }

    // As the Explorer lists a directory: its directories first, each with what is in it, then its files.
    private static void AppendDirectory(StringBuilder text, TreeDirectory directory, string indent)
    {
        foreach (KeyValuePair<string, TreeDirectory> subdirectory in directory.Directories)
        {
            text.AppendLine(indent + subdirectory.Key + DirectorySuffix);
            AppendDirectory(text, subdirectory.Value, indent + Indent);
        }

        foreach (string fileName in directory.FileNames)
            text.AppendLine(indent + fileName);
    }

    private static string? FindRelativePath(Func<string, string> getRelativePath, string path)
    {
        try
        {
            return getRelativePath(path);
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private async Task BrowseAsync()
    {
        string? directory = await _pathPicker.ChooseDirectoryAsync();
        if (directory is not null)
            DestinationDirectory = directory;
    }

    // The dialog closes as the export starts; the progress window shows it running, and a message how it ended.
    private async Task ExportAsync()
    {
        if (!CanExport)
            return;

        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            await _dialogService.AlertAsync(DisplayableText.DesktopLibrary.SelectionNotConnectedTitle, DisplayableText.DesktopLibrary.NotConnected, DisplayableText.Common.Ok);
            return;
        }

        IReadOnlyList<Mod> mods = _mods;
        string destinationDirectory = _destinationDirectory.Trim();
        _settingsStore.Write(Setting.ExportDirectory, destinationDirectory);
        IsOpen = false;
        _isExporting = true;
        try
        {
            ModExportSummary summary = await _modExportService.ExportAsync(api, mods, destinationDirectory, _modPackName.Trim());
            await ShowSummaryAsync(summary, destinationDirectory);
        }
        finally
        {
            // A dialog opened meanwhile for other mods can be used now.
            _isExporting = false;
            Check();
        }
    }

    private async Task ShowSummaryAsync(ModExportSummary summary, string destinationDirectory)
    {
        if (summary.Status == ModExportStatus.DirectoryExists)
        {
            await _dialogService.AlertAsync(DisplayableText.Export.NotExportedTitle, DisplayableText.Export.DirectoryExists(summary.Directory), DisplayableText.Common.Ok);
            return;
        }

        if (summary.Status == ModExportStatus.DirectoryUnwritable)
        {
            await _dialogService.AlertAsync(DisplayableText.Export.NotExportedTitle, DisplayableText.Export.DirectoryUnwritable(destinationDirectory), DisplayableText.Common.Ok);
            return;
        }

        int exportedCount = summary.Results.Count(result => result.Outcome == ModExportOutcome.Exported);
        int notSentCount = summary.Results.Count(result => result.Outcome == ModExportOutcome.Failed);
        int notWrittenCount = summary.Results.Count(result => result.Outcome == ModExportOutcome.WriteFailed);
        List<string> lines = [];
        if (exportedCount > 0)
            lines.Add(DisplayableText.Export.Exported(exportedCount, summary.Directory));

        if (notSentCount > 0)
            lines.Add(DisplayableText.Export.NotSent(notSentCount));

        if (notWrittenCount > 0)
            lines.Add(DisplayableText.Export.NotWritten(notWrittenCount));

        string message = string.Join(Environment.NewLine + Environment.NewLine, lines);
        if (exportedCount == 0)
        {
            await _dialogService.AlertAsync(DisplayableText.Export.NotExportedTitle, message, DisplayableText.Common.Ok);
            return;
        }

        bool opens = await _dialogService.ConfirmAsync(DisplayableText.Export.ExportedTitle, message, DisplayableText.Export.OpenDirectory, DisplayableText.Export.Close);
        if (opens)
            await _directoryOpener.OpenAsync(summary.Directory);
    }

    // One directory in the tree of what is written: its directories and its files, each in the order of their names.
    private sealed class TreeDirectory
    {
        // The separator of the paths inside a mod's directory (ModDirectoryLayout.GetRelativeFilePath).
        private const char PathSeparator = '/';

        public SortedDictionary<string, TreeDirectory> Directories { get; } = new SortedDictionary<string, TreeDirectory>(StringComparer.CurrentCultureIgnoreCase);

        public SortedSet<string> FileNames { get; } = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);

        // The file at relativePath ("painting/x"), with the directories on its way.
        public void AddFile(string relativePath)
        {
            string[] segments = relativePath.Split(PathSeparator);
            TreeDirectory directory = this;
            foreach (string directoryName in segments[..^1])
            {
                if (!directory.Directories.TryGetValue(directoryName, out TreeDirectory? subdirectory))
                {
                    subdirectory = new TreeDirectory();
                    directory.Directories[directoryName] = subdirectory;
                }

                directory = subdirectory;
            }

            directory.FileNames.Add(segments[^1]);
        }
    }
}
