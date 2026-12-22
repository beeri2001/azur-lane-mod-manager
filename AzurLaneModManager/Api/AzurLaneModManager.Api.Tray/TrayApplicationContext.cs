using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Databases;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Releases;
using AzurLaneModManager.WindowsStartup;
using Microsoft.AspNetCore.Connections;

namespace AzurLaneModManager.Api.Tray;

/// <summary>
/// The tray program: runs the Api in this process and shows its state as a tray icon, in the icon's tooltip and on the first line of its menu.
/// A double-click on the icon opens the desktop app; its menu opens the desktop app, switches starting with Windows, opens the Api's settings file, restarts the Api
///  (which reads its settings again), and stops the Api (which ends the program).
/// A stop or restart asked through the Api's routes (an app, or a newer release's launcher for its update) does the same as the menu's.
/// An update asked through them is followed in a release only: the tray program unpacks its part of the newer release's zip while the Api runs on, starts the new
///  launcher, and ends.
/// In a release, the menu also offers that update once the newer release's zip is ready.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private const int NotificationMilliseconds = 10000;
    private const string IconResourceName = "appicon.ico";
    private const string ExplorerProgram = "explorer.exe";
    private static readonly IReadOnlyDictionary<DatabaseRefusal, TrayServerState> CatalogRefusalStates = new Dictionary<DatabaseRefusal, TrayServerState>
    {
        [DatabaseRefusal.OtherKindOfDatabase] = TrayServerState.CatalogOfAnotherKind,
        [DatabaseRefusal.OlderThanMigrations] = TrayServerState.CatalogTooOld,
        [DatabaseRefusal.MigratedByNewerBuild] = TrayServerState.CatalogFromNewerVersion
    };

    private readonly string[] _settingArguments;
    private readonly WindowsStartupEntry _startupEntry;
    private readonly string? _desktopAppStartPath;
    private readonly string? _releaseDirectory;
    private readonly ReleaseZipUnpacker _unpacker;

    // One update at a time, also across a restart, which gives the new server its own requests; held from then on once the new launcher has started.
    private readonly SemaphoreSlim _updateGate = new SemaphoreSlim(1, 1);
    private readonly string _settingsFilePath = Path.Combine(AppContext.BaseDirectory, ApiServer.SettingsFileName);
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _startWithWindowsItem;
    private readonly ToolStripMenuItem _updateItem;
    private readonly ToolStripMenuItem _restartItem;

    // The menu's first line: the same state as the icon's tooltip.
    private readonly ToolStripLabel _stateLabel = new ToolStripLabel(DisplayableText.Tray.Starting);
    private readonly Icon _icon;
    private readonly NotifyIcon _notifyIcon;
    private readonly SynchronizationContext _uiContext;

    // The server's latest start (or restart); a restart and the shutdown wait for it.
    private Task<ApiServer?> _serverTask;

    /// <param name="settingArguments">The Api's "--key=value" settings.</param>
    /// <param name="startupEntry">The entry that starts the tray program with Windows.</param>
    /// <param name="desktopAppStartPath">What starts the desktop app (its launcher in a release, else its program), or null when the tray program does not know it.</param>
    /// <param name="releaseDirectory">The release the tray program runs from, or null when it does not run from one, and so cannot update itself.</param>
    /// <param name="unpacker">Unpacks the tray program's part of a newer release's zip.</param>
    /// <exception cref="InvalidOperationException">Created on a thread without a Windows Forms message loop.</exception>
    public TrayApplicationContext(string[] settingArguments, WindowsStartupEntry startupEntry, string? desktopAppStartPath, string? releaseDirectory, ReleaseZipUnpacker unpacker)
    {
        _settingArguments = settingArguments;
        _startupEntry = startupEntry;
        _desktopAppStartPath = desktopAppStartPath;
        _releaseDirectory = releaseDirectory;
        _unpacker = unpacker;

        ToolStripMenuItem openDesktopAppItem = new ToolStripMenuItem(DisplayableText.Tray.OpenDesktopApp, null, OnOpenDesktopAppClicked);
        openDesktopAppItem.Enabled = desktopAppStartPath is not null;
        openDesktopAppItem.Font = new Font(openDesktopAppItem.Font, FontStyle.Bold);
        _startWithWindowsItem = new ToolStripMenuItem(DisplayableText.Tray.StartWithWindows, null, OnStartWithWindowsClicked);
        ToolStripMenuItem openSettingsFileItem = new ToolStripMenuItem(DisplayableText.Tray.OpenSettingsFile, null, OnOpenSettingsFileClicked);

        // Enabled once the newer release's zip is ready, which is looked up each time the menu opens.
        // Always there in a release: an item that appeared in the open menu would move the others from under the pointer.
        _updateItem = new ToolStripMenuItem(DisplayableText.Tray.Update, null, OnUpdateClicked) { Visible = releaseDirectory is not null, Enabled = false };

        // Enabled once the server has started (or failed to), so a restart never overlaps a start.
        _restartItem = new ToolStripMenuItem(DisplayableText.Tray.Restart, null, OnRestartClicked) { Enabled = false };
        ToolStripMenuItem stopItem = new ToolStripMenuItem(DisplayableText.Tray.Stop, null, OnStopClicked);
        _menu = new ContextMenuStrip();
        _menu.Items.AddRange([_stateLabel, new ToolStripSeparator(), openDesktopAppItem, _startWithWindowsItem, new ToolStripSeparator(), openSettingsFileItem, _updateItem, _restartItem, stopItem]);
        _menu.Opening += OnMenuOpening;
        _icon = LoadTrayIcon();

        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = DisplayableText.Tray.Starting,
            ContextMenuStrip = _menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += OnOpenDesktopAppClicked;

        // Creating the menu (a control) installed the message loop's context; the Api starts off that thread and reports back through it.
        _uiContext = SynchronizationContext.Current
            ?? throw new InvalidOperationException("The tray program needs a Windows Forms message loop.");
        _serverTask = Task.Run(StartServerAsync);
    }

    /// <summary>
    /// Stop the Api and release it, once the program's message loop has ended.
    /// Nothing happens when it never started.
    /// </summary>
    public Task ShutDownServerAsync() =>
        StopServerAsync(_serverTask);

    protected override void ExitThreadCore()
    {
        // The icon goes at once, not only when the process ends.
        _notifyIcon.Visible = false;
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _notifyIcon.Dispose();
            _icon.Dispose();
            _menu.Dispose();
            _updateGate.Dispose();
        }

        base.Dispose(disposing);
    }

    // The size the tray shows, so Windows takes the image drawn for it instead of shrinking a bigger one.
    private static Icon LoadTrayIcon()
    {
        using Stream stream = typeof(TrayApplicationContext).Assembly.GetManifestResourceStream(IconResourceName)
            ?? throw new InvalidOperationException("The tray program was built without its icon.");

        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    // The server that start left running, if any, stops before the new one starts: both listen on a port, often the same one.
    // The icon says so at once: stopping waits for the requests in progress, which can take a while.
    private async Task<ApiServer?> RestartServerAsync(Task<ApiServer?> previousStart)
    {
        ShowState(TrayServerState.Starting, port: 0);

        try
        {
            await StopServerAsync(previousStart);
        }
        catch (Exception)
        {
            // It is released even so; should it still hold its port, the start says the port is in use.
        }

        return await StartServerAsync();
    }

    private static async Task StopServerAsync(Task<ApiServer?> start)
    {
        ApiServer? server = await start;
        if (server is null)
            return;

        try
        {
            await server.StopAsync(CancellationToken.None);
        }
        finally
        {
            await server.DisposeAsync();
        }
    }

    // Reads the settings files again each time, so a restart picks up what was changed in them.
    private async Task<ApiServer?> StartServerAsync()
    {
        ApiServer server;
        try
        {
            server = ApiServer.Factory.Create(_settingArguments, new ServerHost(updateFileKind: _releaseDirectory is null ? null : ReleaseFileKinds.DesktopAndApiWindowsX64));
        }
        catch (Exception)
        {
            ShowState(TrayServerState.CouldNotStart, port: 0);

            return null;
        }

        int port = server.NetworkSettings.Port;
        try
        {
            await server.StartAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            ShowState(IsPortInUse(exception) ? TrayServerState.PortInUse : TrayServerState.CouldNotStart, port);
            try
            {
                await server.DisposeAsync();
            }
            catch (Exception)
            {
                // Releasing a server that never started has nothing left to clean up that matters; the state is shown and Restart is enabled again.
            }

            return null;
        }

        // The catalog is opened now, not at the first request, so a refused one shows on the icon before an app runs into it.
        DatabaseRefusal? catalogRefusal = await CheckCatalogAsync(server);
        ShowState(catalogRefusal is null ? TrayServerState.Running : CatalogRefusalStates[catalogRefusal.Value], port);
        FollowEndingRequest(server);
        FollowUpdateRequest(server.UpdateRequests);

        return server;
    }

    // A stop or restart asked through the Api's routes does what the menu's Stop and Restart do.
    // Read here, while the start still holds the server: the program's shutdown waits for that start before it releases the server.
    private void FollowEndingRequest(ApiServer server)
    {
        Task<ServerEnding> requested = server.EndingRequested;
        Task.Run(() => WaitForEndingRequestAsync(requested));
    }

    private async Task WaitForEndingRequestAsync(Task<ServerEnding> requested)
    {
        try
        {
            ServerEnding ending = await requested;
            _uiContext.Post(_ => EndAsRequested(ending), null);
        }
        catch (OperationCanceledException)
        {
            // The server was released without such a request (restarted from the menu, or stopped with the program).
        }
        catch (InvalidOperationException)
        {
            // Stopped from the menu just as the request came: the message loop has ended, and the program is ending already.
        }
    }

    // Read here too, while the start still holds the server.
    private void FollowUpdateRequest(ServerUpdateService updates) =>
        Task.Run(() => UpdateAsRequestedAsync(updates));

    // The zip is unpacked while the Api runs on, so an update that cannot be started leaves it running as it was, and a later request tries again.
    private async Task UpdateAsRequestedAsync(ServerUpdateService updates)
    {
        ReadyReleaseFile zip;
        try
        {
            zip = await updates.Requested;
        }
        catch (OperationCanceledException)
        {
            // The server was released without such a request (restarted from the menu, or stopped with the program).
            return;
        }

        // A request while another update is unpacked is not followed; the first one decides.
        if (!_updateGate.Wait(0))
        {
            updates.AllowAnotherRequest();
            FollowUpdateRequest(updates);
            return;
        }

        bool started = TryStartUpdate(zip);
        if (!started)
            _updateGate.Release();

        try
        {
            if (started)
                _uiContext.Post(_ => ExitThread(), null);
            else
                _uiContext.Post(_ => ShowError(DisplayableText.Tray.NotUpdatedTitle, DisplayableText.Tray.NotUpdatedDetail), null);
        }
        catch (InvalidOperationException)
        {
            // Stopped from the menu while the zip was unpacked: the message loop has ended, and the program is ending already.
        }

        if (!started)
        {
            updates.AllowAnotherRequest();
            FollowUpdateRequest(updates);
        }
    }

    // The new launcher waits for this program to end, swaps in the new version and starts it, with the same settings arguments.
    private bool TryStartUpdate(ReadyReleaseFile zip)
    {
        if (_releaseDirectory is null)
            return false;

        try
        {
            if (_unpacker.Unpack(zip.Path, _releaseDirectory, LaunchedProgram.ModServer) != ReleaseUnpackResult.Unpacked)
                return false;

            string updateDirectory = Path.Combine(_releaseDirectory, ReleaseLayout.UpdateDirectoryName, ReleaseLayout.ProgramDirectoryNames[LaunchedProgram.ModServer]);
            ProcessStartInfo startInfo = new ProcessStartInfo(Path.Combine(updateDirectory, ReleaseLayout.LauncherFileNames[LaunchedProgram.ModServer]))
            {
                UseShellExecute = false,
                // Not this program's own directory, which the launcher is about to move.
                WorkingDirectory = _releaseDirectory
            };
            startInfo.ArgumentList.Add(LauncherArguments.ApplyUpdate);
            startInfo.ArgumentList.Add($"{LauncherArguments.WaitForProcessPrefix}{Environment.ProcessId}");
            foreach (string argument in _settingArguments)
                startInfo.ArgumentList.Add(argument);

            using Process? launcher = Process.Start(startInfo);

            return launcher is not null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            return false;
        }
    }

    // A restart from the menu that is still starting already reads the settings again.
    private void EndAsRequested(ServerEnding ending)
    {
        if (ending == ServerEnding.Stop)
            ExitThread();
        else if (_restartItem.Enabled)
            Restart();
    }

    // Another failure, such as a file another program holds, is not a refusal: it may pass, so the requests try again and report it themselves.
    private static async Task<DatabaseRefusal?> CheckCatalogAsync(ApiServer server)
    {
        try
        {
            return await server.CheckModCatalogAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void ShowState(TrayServerState state, int port)
    {
        try
        {
            _uiContext.Post(_ => ShowStateOnIcon(state, port), null);
        }
        catch (InvalidOperationException)
        {
            // Stopped while the Api was starting: the message loop has ended, and there is no icon left to show it on.
        }
    }

    private void ShowStateOnIcon(TrayServerState state, int port)
    {
        _restartItem.Enabled = state is not TrayServerState.Starting;

        switch (state)
        {
            case TrayServerState.Starting:
                ShowStateText(DisplayableText.Tray.Starting);
                break;
            case TrayServerState.Running:
                ShowStateText(DisplayableText.Tray.Running(port));
                break;
            case TrayServerState.PortInUse:
                ShowStateText(DisplayableText.Tray.PortInUse(port));
                ShowError(DisplayableText.Tray.StartFailedTitle, DisplayableText.Tray.PortInUseDetail(port));
                break;
            case TrayServerState.CouldNotStart:
                ShowStateText(DisplayableText.Tray.CouldNotStart);
                ShowError(DisplayableText.Tray.StartFailedTitle, DisplayableText.Tray.StartFailedDetail);
                break;
            case TrayServerState.CatalogOfAnotherKind:
                ShowCatalogUnavailable(DisplayableText.Tray.CatalogOfAnotherKindDetail);
                break;
            case TrayServerState.CatalogTooOld:
                ShowCatalogUnavailable(DisplayableText.Tray.CatalogTooOldDetail);
                break;
            case TrayServerState.CatalogFromNewerVersion:
                ShowCatalogUnavailable(DisplayableText.Tray.CatalogFromNewerVersionDetail);
                break;
        }

        void ShowCatalogUnavailable(string detail)
        {
            ShowStateText(DisplayableText.Tray.CatalogUnavailable);
            ShowError(DisplayableText.Tray.CatalogUnavailableTitle, detail);
        }
    }

    private void ShowStateText(string text)
    {
        _notifyIcon.Text = text;
        _stateLabel.Text = text;
    }

    private void ShowError(string title, string text) =>
        _notifyIcon.ShowBalloonTip(NotificationMilliseconds, title, text, ToolTipIcon.Error);

    private void OnMenuOpening(object? sender, CancelEventArgs e)
    {
        _startWithWindowsItem.Checked = _startupEntry.IsRegistered();

        if (_releaseDirectory is null)
            return;

        Task<ApiServer?> start = _serverTask;
        Task.Run(() => EnableUpdateItemAsync(start));
    }

    // The lookup may have to ask GitHub, so the item can become enabled just after the menu has opened.
    private async Task EnableUpdateItemAsync(Task<ApiServer?> start)
    {
        bool isReady;
        try
        {
            ApiServer? server = await start;
            isReady = server is not null && await server.UpdateFinder.FindAsync(CancellationToken.None) is not null;
        }
        catch (Exception)
        {
            // The server was restarted during the lookup, or the lookup failed: the next time the menu opens looks again.
            isReady = false;
        }

        try
        {
            _uiContext.Post(_ => _updateItem.Enabled = isReady, null);
        }
        catch (InvalidOperationException)
        {
            // Stopped during the lookup: the message loop has ended, and there is no menu left to show it in.
        }
    }

    private void OnUpdateClicked(object? sender, EventArgs e)
    {
        Task<ApiServer?> start = _serverTask;
        Task.Run(() => RequestUpdateAsync(start));
    }

    // The same request the route makes, so an update from the menu is followed like one an app asked for.
    private async Task RequestUpdateAsync(Task<ApiServer?> start)
    {
        try
        {
            ApiServer? server = await start;
            ReadyReleaseFile? zip = server is null ? null : await server.UpdateFinder.FindAsync(CancellationToken.None);
            if (server is not null && zip is not null)
            {
                server.UpdateRequests.Request(zip);

                return;
            }
        }
        catch (Exception)
        {
            // The server was restarted during the lookup, or the lookup failed: said below, and the user can try again.
        }

        try
        {
            _uiContext.Post(_ => ShowError(DisplayableText.Tray.NotUpdatedTitle, DisplayableText.Tray.NotUpdatedDetail), null);
        }
        catch (InvalidOperationException)
        {
            // Stopped during the lookup: the message loop has ended, and the program is ending already.
        }
    }

    private void OnOpenDesktopAppClicked(object? sender, EventArgs e)
    {
        if (_desktopAppStartPath is null)
            return;

        // In its own directory, not in the tray program's: Windows refuses to move a directory that a running program has as its current one, which would stop the
        //  mod server's update.
        try
        {
            Process.Start(new ProcessStartInfo(_desktopAppStartPath) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(_desktopAppStartPath)! });
        }
        catch (Win32Exception)
        {
            ShowError(DisplayableText.Tray.DesktopAppNotOpenedTitle, DisplayableText.Tray.DesktopAppNotOpenedDetail);
        }
    }

    private void OnStartWithWindowsClicked(object? sender, EventArgs e)
    {
        try
        {
            if (_startupEntry.IsRegistered())
                _startupEntry.Unregister();
            else
                _startupEntry.Register();
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException)
        {
            ShowError(DisplayableText.Tray.StartWithWindowsNotChangedTitle, DisplayableText.Tray.StartWithWindowsNotChangedDetail);
        }
    }

    // When Windows has no program for it (or it is missing), Explorer opens its directory instead, with the file selected when it is there.
    private void OnOpenSettingsFileClicked(object? sender, EventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(_settingsFilePath) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            OpenSettingsFileDirectory();
        }
    }

    private void OpenSettingsFileDirectory()
    {
        string arguments = File.Exists(_settingsFilePath) ? $"/select,\"{_settingsFilePath}\"" : $"\"{AppContext.BaseDirectory}\"";
        try
        {
            Process.Start(new ProcessStartInfo(ExplorerProgram, arguments) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            ShowError(DisplayableText.Tray.SettingsFileNotOpenedTitle, DisplayableText.Tray.SettingsFileNotOpenedDetail);
        }
    }

    private void OnRestartClicked(object? sender, EventArgs e) =>
        Restart();

    // Disabled at once, not only when the start shows its state, so a second click cannot start another restart behind it.
    private void Restart()
    {
        _restartItem.Enabled = false;
        _restartItem.Text = DisplayableText.Tray.RestartWithLast(DateTime.Now);
        Task<ApiServer?> previousStart = _serverTask;
        _serverTask = Task.Run(() => RestartServerAsync(previousStart));
    }

    private void OnStopClicked(object? sender, EventArgs e) =>
        ExitThread();

    private static bool IsPortInUse(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is AddressInUseException)
                return true;
        }

        return false;
    }
}
