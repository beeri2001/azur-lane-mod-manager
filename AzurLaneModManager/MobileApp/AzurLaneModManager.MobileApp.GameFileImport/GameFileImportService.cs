using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// The import from Android: finds the modded files in the game that no library mod has (<see cref="GameFileScanner"/>), and sends the new ones to the mod server
///  (<see cref="GameFileSender"/>), which keeps them until the desktop app imports them.
/// Only one scan or send runs at a time; one asked for while another runs does not start.
/// The last scan is kept in memory only, and what was sent since is taken out of its new files.
/// What was sent can be forgotten, so the files are offered again (<see cref="TryOfferSentFilesAgainAsync"/>).
/// Publishes <see cref="GameFileImportChanged"/> when a scan, a send or forgetting what was sent starts and when it ends, and when the count of sent files is loaded.
/// </summary>
public sealed class GameFileImportService
{
    private const string ScannedValue = "true";

    private readonly GameFileScanner _scanner;
    private readonly GameFileSender _sender;
    private readonly SentGameFileStore _sentGameFileStore;
    private readonly IApiDiscovery _apiDiscovery;
    private readonly ISettingsStore _settingsStore;
    private readonly IEventBus _eventBus;
    private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
    private volatile GameFileScanResult? _lastScan;
    private volatile GameFileSendResult? _lastSend;
    private volatile GameFileImportActivity _activity = GameFileImportActivity.None;
    // -1 until loaded.
    private volatile int _sentFileCount = -1;

    /// <summary>
    /// What the last scan since the app started found; null before the first.
    /// </summary>
    public GameFileScanResult? LastScan => _lastScan;

    /// <summary>
    /// How the last send since the app started went; null before the first, and again once a scan starts.
    /// </summary>
    public GameFileSendResult? LastSend => _lastSend;

    public GameFileImportActivity Activity => _activity;

    /// <summary>
    /// How many files the phone sent to the mod server and remembers; null until loaded (<see cref="LoadSentFileCountAsync"/>) or until the first send.
    /// </summary>
    public int? SentFileCount => _sentFileCount < 0 ? null : _sentFileCount;

    public GameFileImportService(GameFileScanner scanner, GameFileSender sender, SentGameFileStore sentGameFileStore, IApiDiscovery apiDiscovery, ISettingsStore settingsStore, IEventBus eventBus)
    {
        _scanner = scanner;
        _sender = sender;
        _sentGameFileStore = sentGameFileStore;
        _apiDiscovery = apiDiscovery;
        _settingsStore = settingsStore;
        _eventBus = eventBus;
    }

    /// <summary>
    /// Scan the game's files, unless a scan or a send runs already; then returns null.
    /// A scan that ran to its end counts as the first-start scan too (<see cref="ScanIfNeverScannedAsync"/>).
    /// </summary>
    public async Task<GameFileScanResult?> TryScanAsync(CancellationToken cancellationToken = default)
    {
        if (!await TryEnterAsync(GameFileImportActivity.Scanning))
            return null;

        _lastSend = null;
        try
        {
            GameFileScanResult result = await _scanner.ScanAsync(cancellationToken);
            _lastScan = result;

            if (result.Outcome == GameFileScanOutcome.Scanned)
                _settingsStore.Write(Setting.GameFilesScanned, ScannedValue);

            return result;
        }
        finally
        {
            Leave();
        }
    }

    /// <summary>
    /// The scan at the app's first start: scan unless a scan ever ran to its end on this phone.
    /// Returns null when it did not scan (scanned before, or another scan or send runs).
    /// A scan that could not run (the game's files cannot be reached, the game was never started) does not count, so the next call tries again.
    /// </summary>
    public Task<GameFileScanResult?> ScanIfNeverScannedAsync(CancellationToken cancellationToken = default) =>
        _settingsStore.Read(Setting.GameFilesScanned) is null ? TryScanAsync(cancellationToken) : Task.FromResult<GameFileScanResult?>(null);

    /// <summary>
    /// Send the new files of the last scan to the mod server that was found, unless a scan or a send runs already; then returns null.
    /// The files that arrived are no longer new in <see cref="LastScan"/>.
    /// </summary>
    public async Task<GameFileSendResult?> TrySendAsync(CancellationToken cancellationToken = default)
    {
        GameFileScanResult? scan = _lastScan;
        if (scan is null || scan.NewFiles.Count == 0)
            return null;

        if (!await TryEnterAsync(GameFileImportActivity.Sending))
            return null;

        try
        {
            GameFileSendResult result = _apiDiscovery.Api is DiscoveredApi api
                ? await _sender.SendAsync(api, scan.NewFiles, scan.ReferenceFiles, cancellationToken)
                : GameFileSendResult.Factory.NotSent(GameFileSendOutcome.NoModServer);

            _lastScan = scan.WithoutNew(result.SentPaths.ToHashSet(StringComparer.Ordinal));
            _lastSend = result;
            _sentFileCount = await _sentGameFileStore.CountAsync(cancellationToken);

            return result;
        }
        finally
        {
            Leave();
        }
    }

    /// <summary>
    /// Forget which files were sent, so they are offered again: the last scan's files are all new again, without a new scan; without a scan yet, the next scan
    ///  offers them.
    /// Nothing is deleted or sent. Returns false, doing nothing, while a scan or a send runs.
    /// </summary>
    public async Task<bool> TryOfferSentFilesAgainAsync(CancellationToken cancellationToken = default)
    {
        if (!await TryEnterAsync(GameFileImportActivity.ForgettingSent))
            return false;

        try
        {
            await _sentGameFileStore.ClearAsync(cancellationToken);
            _lastScan = _lastScan?.WithAllNew();
            _lastSend = null;
            _sentFileCount = 0;

            return true;
        }
        finally
        {
            Leave();
        }
    }

    /// <summary>
    /// Read how many files were sent (<see cref="SentFileCount"/>).
    /// </summary>
    public async Task LoadSentFileCountAsync(CancellationToken cancellationToken = default)
    {
        _sentFileCount = await _sentGameFileStore.CountAsync(cancellationToken);
        _eventBus.Publish(new GameFileImportChanged());
    }

    // The one place the gate is entered: false when a scan or a send runs.
    private async Task<bool> TryEnterAsync(GameFileImportActivity activity)
    {
        if (!await _gate.WaitAsync(TimeSpan.Zero))
            return false;

        _activity = activity;
        _eventBus.Publish(new GameFileImportChanged());

        return true;
    }

    private void Leave()
    {
        _activity = GameFileImportActivity.None;
        _gate.Release();
        _eventBus.Publish(new GameFileImportChanged());
    }
}
