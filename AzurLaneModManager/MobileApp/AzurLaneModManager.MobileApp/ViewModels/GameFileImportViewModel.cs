using System.Windows.Input;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.GameFileImport;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The import from Android, as the home page's card and the settings' row show it: what the scan of the game's files found that no library mod has, the offer to
///  send it to the mod server for import, and how the sending went.
/// The card shows while there are files to send and the user did not answer "Not now", and after a send until it is closed; a new scan shows it again.
/// </summary>
public sealed class GameFileImportViewModel : ViewModelBase
{
    private const int NamedKindCount = 3;

    // The kinds of files the card names, by their game directory; the largest few are named, the rest count as other files.
    private static readonly Dictionary<string, Func<int, string>> KindTextsByDirectory = new Dictionary<string, Func<int, string>>(StringComparer.Ordinal)
    {
        [AzurLaneFileConstants.BundleDirectories.Painting] = DisplayableText.GameFileImport.Paintings,
        [AzurLaneFileConstants.BundleDirectories.PaintingFace] = DisplayableText.GameFileImport.PaintingFaces,
        [AzurLaneFileConstants.BundleDirectories.ShipyardIcon] = DisplayableText.GameFileImport.ShipyardIcons,
        [AzurLaneFileConstants.BundleDirectories.Live2D] = DisplayableText.GameFileImport.Live2DModels,
        [AzurLaneFileConstants.BundleDirectories.SpinePainting] = DisplayableText.GameFileImport.SpinePaintings,
        [AzurLaneFileConstants.BundleDirectories.LoadingBackgrounds] = DisplayableText.GameFileImport.LoadingScreens,
        [AzurLaneFileConstants.BundleDirectories.Gallery] = DisplayableText.GameFileImport.GalleryPictures
    };

    private static readonly Dictionary<GameFileScanOutcome, string> TextsByUnscannedOutcome = new Dictionary<GameFileScanOutcome, string>
    {
        [GameFileScanOutcome.GameNotInstalled] = DisplayableText.GameFileImport.GameNotInstalled,
        [GameFileScanOutcome.GameFilesUnreachable] = DisplayableText.GameFileImport.GameFilesUnreachable,
        [GameFileScanOutcome.GameNeverStarted] = DisplayableText.GameFileImport.GameNeverStarted,
        [GameFileScanOutcome.ReadFailed] = DisplayableText.GameFileImport.ReadFailed
    };

    private readonly GameFileImportService _gameFileImportService;
    private readonly IErrorReporter _errorReporter;
    private readonly AsyncRelayCommand _scanCommand;
    private readonly AsyncRelayCommand _sendCommand;
    // What "Not now" or "Close" answered: the card stays hidden for these, until a new scan or send.
    private GameFileScanResult? _hiddenScan;
    private GameFileSendResult? _hiddenSend;
    private bool _isCardVisible;
    private string _cardText = string.Empty;
    private string _hideText = DisplayableText.GameFileImport.NotNow;
    private bool _canSend;
    private string _scanDetail = DisplayableText.GameFileImport.ScanHint;
    private string _sendResult = string.Empty;

    /// <summary>
    /// Whether the home page shows the card.
    /// </summary>
    public bool IsCardVisible
    {
        get => _isCardVisible;
        private set => SetProperty(ref _isCardVisible, value);
    }

    /// <summary>
    /// What the card says: what was found, that it is being sent, or how the sending went.
    /// </summary>
    public string CardText
    {
        get => _cardText;
        private set => SetProperty(ref _cardText, value);
    }

    /// <summary>
    /// "Not now" while the card offers to send, "Close" once it only says how the sending went.
    /// </summary>
    public string HideText
    {
        get => _hideText;
        private set => SetProperty(ref _hideText, value);
    }

    /// <summary>
    /// Whether there are new files to send and nothing runs: the card and the settings offer "Send to mod server for import".
    /// </summary>
    public bool CanSend
    {
        get => _canSend;
        private set => SetProperty(ref _canSend, value);
    }

    /// <summary>
    /// The settings row's line under "Scan game files for unknown mods": what it does, that it runs, or what the last scan found.
    /// </summary>
    public string ScanDetail
    {
        get => _scanDetail;
        private set => SetProperty(ref _scanDetail, value);
    }

    /// <summary>
    /// How the last send went, for the settings row; empty when there was none since the last scan.
    /// </summary>
    public string SendResult
    {
        get => _sendResult;
        private set
        {
            if (SetProperty(ref _sendResult, value))
                OnPropertyChanged(nameof(HasSendResult));
        }
    }

    public bool HasSendResult => _sendResult.Length > 0;

    public ICommand ScanCommand => _scanCommand;

    public ICommand SendCommand => _sendCommand;

    public ICommand HideCommand { get; }

    public GameFileImportViewModel(GameFileImportService gameFileImportService, IEventBus eventBus, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _gameFileImportService = gameFileImportService;
        _errorReporter = errorReporter;

        _scanCommand = CreateAsyncCommand(DisplayableText.Actions.GameFileImport.Scan, ScanAsync, IsIdle);
        _sendCommand = CreateAsyncCommand(DisplayableText.Actions.GameFileImport.Send, SendAsync, () => _canSend);
        HideCommand = CreateCommand(DisplayableText.Actions.GameFileImport.HideCard, HideCard);

        eventBus.Subscribe<GameFileImportChanged>(_ => Refresh(), EventDelivery.OnMainThread);
        Refresh();
    }

    /// <summary>
    /// The scan at the app's first start: scans in the background unless a scan ever ran to its end on this phone (see
    ///  <see cref="GameFileImportService.ScanIfNeverScannedAsync"/>); one that could not run yet is tried again at the next call.
    /// </summary>
    public void ScanIfNeverScanned()
    {
        Task.Run(ScanInBackgroundAsync);

        async Task ScanInBackgroundAsync()
        {
            try
            {
                await _gameFileImportService.ScanIfNeverScannedAsync();
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Scanning the game's files at the first start");
            }
        }
    }

    // The scan and the sending read the game's files and hash them, which must not happen on the main thread.
    private Task ScanAsync() =>
        Task.Run(() => _gameFileImportService.TryScanAsync());

    private Task SendAsync() =>
        Task.Run(() => _gameFileImportService.TrySendAsync());

    private bool IsIdle() =>
        _gameFileImportService.Activity == GameFileImportActivity.None;

    private void HideCard()
    {
        _hiddenScan = _gameFileImportService.LastScan;
        _hiddenSend = _gameFileImportService.LastSend;
        Refresh();
    }

    private void Refresh()
    {
        GameFileImportActivity activity = _gameFileImportService.Activity;
        GameFileScanResult? scan = _gameFileImportService.LastScan;
        GameFileSendResult? send = _gameFileImportService.LastSend;
        int newCount = scan?.NewFiles.Count ?? 0;

        CanSend = activity == GameFileImportActivity.None && newCount > 0;
        ScanDetail = activity == GameFileImportActivity.Scanning ? DisplayableText.GameFileImport.Scanning : DescribeScan(scan);
        SendResult = send is null ? string.Empty : DescribeSend(send);

        bool isSendShown = send is not null && send != _hiddenSend;
        bool isScanShown = newCount > 0 && scan != _hiddenScan;
        IsCardVisible = activity == GameFileImportActivity.Sending || isSendShown || isScanShown;
        CardText = (activity, isSendShown) switch
        {
            (GameFileImportActivity.Sending, _) => DisplayableText.GameFileImport.Sending(newCount),
            (_, true) => SendResult,
            _ when scan is not null && newCount > 0 => DescribeFound(scan.NewFiles),
            _ => string.Empty
        };
        HideText = newCount > 0 ? DisplayableText.GameFileImport.NotNow : DisplayableText.GameFileImport.Close;

        _scanCommand.RaiseCanExecuteChanged();
        _sendCommand.RaiseCanExecuteChanged();
    }

    private static string DescribeScan(GameFileScanResult? scan)
    {
        if (scan is null)
            return DisplayableText.GameFileImport.ScanHint;

        if (TextsByUnscannedOutcome.TryGetValue(scan.Outcome, out string? text))
            return text;

        if (scan.Files.Count == 0)
            return DisplayableText.GameFileImport.NoneFound;

        string size = DisplayableText.ModEditing.Size(scan.Files.Sum(file => file.Length));

        return DisplayableText.GameFileImport.FoundInSettings(scan.Files.Count, size, scan.NewFiles.Count);
    }

    private static string DescribeSend(GameFileSendResult send) =>
        send.Outcome switch
        {
            GameFileSendOutcome.NoModServer => DisplayableText.GameFileImport.NoModServer,
            GameFileSendOutcome.NoRoom => DisplayableText.GameFileImport.NoRoom,
            GameFileSendOutcome.ModServerUnreachable => DisplayableText.GameFileImport.ModServerLost(send.SentPaths.Count),
            GameFileSendOutcome.GameFilesUnreachable => DisplayableText.GameFileImport.GameFilesLost(send.SentPaths.Count),
            _ => DisplayableText.GameFileImport.Sent(send.SentPaths.Count, send.FailedCount)
        };

    // "212 modded files that no mod in your library has: 180 paintings, 30 painting faces and 2 other files (1.4 GB)."
    private static string DescribeFound(IReadOnlyList<UnknownGameFile> files)
    {
        IEnumerable<(string Directory, int Count)> groupQuery =
            from file in files
            group file by GetGameDirectory(file.TargetPath) into directoryGroup
            where KindTextsByDirectory.ContainsKey(directoryGroup.Key)
            orderby directoryGroup.Count() descending
            select (directoryGroup.Key, directoryGroup.Count());

        List<(string Directory, int Count)> namedGroups = groupQuery.Take(NamedKindCount).ToList();

        IEnumerable<string> kindQuery =
            from namedGroup in namedGroups
            select KindTextsByDirectory[namedGroup.Directory](namedGroup.Count);

        List<string> kinds = kindQuery.ToList();
        int otherCount = files.Count - namedGroups.Sum(namedGroup => namedGroup.Count);
        if (otherCount > 0)
            kinds.Add(DisplayableText.GameFileImport.OtherFiles(otherCount));

        string size = DisplayableText.ModEditing.Size(files.Sum(file => file.Length));

        return DisplayableText.GameFileImport.Found(files.Count, DisplayableText.GameFileImport.Kinds(kinds), size);
    }

    // "AssetBundles/painting/x" is in "painting".
    private static string GetGameDirectory(string targetPath)
    {
        string[] segments = targetPath.Split('/');

        return segments.Length > 2 ? segments[1] : string.Empty;
    }
}
