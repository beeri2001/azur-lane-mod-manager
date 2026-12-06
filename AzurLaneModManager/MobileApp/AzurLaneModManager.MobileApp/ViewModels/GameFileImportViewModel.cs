using System.Windows.Input;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.GameFileImport;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Snapshots;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The import from Android, as the home page's card and the settings' row show it: what the scan of the game's files found that the library doesn't know, the offer to
///  send it to the mod server for import, and how the sending went.
/// The card shows while there are files to send and the user did not answer "Not now", and after a send until it is closed; a new scan shows it again.
/// While it sends, the card's buttons give way to how far the send got.
/// </summary>
public sealed class GameFileImportViewModel : ViewModelBase
{
    private static readonly Dictionary<GameFileScanOutcome, string> TextsByUnscannedOutcome = new Dictionary<GameFileScanOutcome, string>
    {
        [GameFileScanOutcome.GameNotInstalled] = DisplayableText.GameFileImport.GameNotInstalled,
        [GameFileScanOutcome.GameFilesUnreachable] = DisplayableText.GameFileImport.GameFilesUnreachable,
        [GameFileScanOutcome.GameNeverStarted] = DisplayableText.GameFileImport.GameNeverStarted,
        [GameFileScanOutcome.ReadFailed] = DisplayableText.GameFileImport.ReadFailed
    };

    private readonly GameFileImportService _gameFileImportService;
    private readonly IProgressService _progressService;
    private readonly IErrorReporter _errorReporter;
    private readonly AsyncRelayCommand _scanCommand;
    private readonly AsyncRelayCommand _sendCommand;
    private readonly AsyncRelayCommand _offerAgainCommand;
    // What "Not now" or "Close" answered: the card stays hidden for these, until a new scan or send.
    private GameFileScanResult? _hiddenScan;
    private GameFileSendResult? _hiddenSend;
    private bool _isCardVisible;
    private string _cardText = string.Empty;
    private string _hideText = DisplayableText.GameFileImport.NotNow;
    private bool _canSend;
    private string _scanDetail = DisplayableText.GameFileImport.ScanHint;
    private string _sendResult = string.Empty;
    private bool _isSending;
    private string _sendProgress = string.Empty;
    private bool _canOfferAgain;
    private string _sentDetail = string.Empty;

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
    /// Whether the files are being sent: the card shows <see cref="SendProgress"/> in place of its buttons.
    /// </summary>
    public bool IsSending
    {
        get => _isSending;
        private set
        {
            if (SetProperty(ref _isSending, value))
                OnPropertyChanged(nameof(AreCardButtonsVisible));
        }
    }

    public bool AreCardButtonsVisible => !_isSending;

    /// <summary>
    /// How far the send got: "Sending 120 of 3433 files…".
    /// </summary>
    public string SendProgress
    {
        get => _sendProgress;
        private set => SetProperty(ref _sendProgress, value);
    }

    /// <summary>
    /// Whether there are new files to send and nothing runs: the card and the settings offer "Send to mod server".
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

    /// <summary>
    /// Whether files were sent and nothing runs: the settings offer to forget which files were sent, so they are offered again.
    /// </summary>
    public bool CanOfferAgain
    {
        get => _canOfferAgain;
        private set => SetProperty(ref _canOfferAgain, value);
    }

    /// <summary>
    /// The settings row's line under "Offer sent files again": how many files were sent; empty until counted.
    /// </summary>
    public string SentDetail
    {
        get => _sentDetail;
        private set => SetProperty(ref _sentDetail, value);
    }

    public ICommand ScanCommand => _scanCommand;

    public ICommand SendCommand => _sendCommand;

    public ICommand OfferAgainCommand => _offerAgainCommand;

    public ICommand HideCommand { get; }

    /// <summary>
    /// Counts the sent files, for <see cref="SentDetail"/>; the settings run it when they show.
    /// </summary>
    public ICommand LoadSentCountCommand { get; }

    public GameFileImportViewModel(GameFileImportService gameFileImportService, IProgressService progressService, IEventBus eventBus, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _gameFileImportService = gameFileImportService;
        _progressService = progressService;
        _errorReporter = errorReporter;

        _scanCommand = CreateAsyncCommand(DisplayableText.Actions.GameFileImport.Scan, ScanAsync, IsIdle);
        _sendCommand = CreateAsyncCommand(DisplayableText.Actions.GameFileImport.Send, SendAsync, () => _canSend);
        _offerAgainCommand = CreateAsyncCommand(DisplayableText.Actions.GameFileImport.OfferAgain, OfferAgainAsync, () => _canOfferAgain);
        HideCommand = CreateCommand(DisplayableText.Actions.GameFileImport.HideCard, HideCard);
        LoadSentCountCommand = CreateAsyncCommand(DisplayableText.Actions.GameFileImport.LoadSentCount, LoadSentCountAsync);

        eventBus.Subscribe<GameFileImportChanged>(_ => Refresh(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ProgressChanged>(OnProgressChanged, EventDelivery.OnMainThread);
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

    private Task SendAsync()
    {
        SendProgress = DisplayableText.GameFileImport.SendProgress(0, _gameFileImportService.LastScan?.NewFiles.Count ?? 0);

        return Task.Run(() => _gameFileImportService.TrySendAsync());
    }

    // The send's steps are its files.
    private void OnProgressChanged(ProgressChanged progress)
    {
        if (progress.Kind is not GameFileImportProgressKind.Send)
            return;

        ProgressSnapshot? snapshot = progress.FinalSnapshot ?? _progressService.GetOperation(progress.OperationId);
        if (snapshot is not null)
            SendProgress = DisplayableText.GameFileImport.SendProgress(snapshot.DoneCount, snapshot.TotalCount);
    }

    private Task OfferAgainAsync() =>
        Task.Run(() => _gameFileImportService.TryOfferSentFilesAgainAsync());

    private Task LoadSentCountAsync() =>
        Task.Run(() => _gameFileImportService.LoadSentFileCountAsync());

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
        int? sentCount = _gameFileImportService.SentFileCount;
        CanOfferAgain = activity == GameFileImportActivity.None && sentCount > 0;
        SentDetail = sentCount switch
        {
            null => string.Empty,
            0 => DisplayableText.GameFileImport.NothingSent,
            _ => DisplayableText.GameFileImport.SentCount(sentCount.Value)
        };

        bool isSendShown = send is not null && send != _hiddenSend;
        bool isScanShown = newCount > 0 && scan != _hiddenScan;
        IsSending = activity == GameFileImportActivity.Sending;
        IsCardVisible = IsSending || isSendShown || isScanShown;
        CardText = (IsSending, isSendShown) switch
        {
            (false, true) => SendResult,
            _ when scan is not null && newCount > 0 => DescribeFound(scan.NewFiles),
            _ => string.Empty
        };
        HideText = newCount > 0 ? DisplayableText.GameFileImport.NotNow : DisplayableText.GameFileImport.Close;

        _scanCommand.RaiseCanExecuteChanged();
        _sendCommand.RaiseCanExecuteChanged();
        _offerAgainCommand.RaiseCanExecuteChanged();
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

    // "Found 212 modded files not known by mods in the library (1.4 GB)."
    private static string DescribeFound(IReadOnlyList<UnknownGameFile> files) =>
        DisplayableText.GameFileImport.Found(files.Count, DisplayableText.ModEditing.Size(files.Sum(file => file.Length)));
}
