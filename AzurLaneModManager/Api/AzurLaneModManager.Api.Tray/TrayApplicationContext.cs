using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using AzurLaneModManager.Databases;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.WindowsStartup;
using Microsoft.AspNetCore.Connections;

namespace AzurLaneModManager.Api.Tray;

/// <summary>
/// The tray program: runs the Api in this process and shows its state as a tray icon.
/// A double-click on the icon opens the desktop app; its menu opens the desktop app, switches starting with Windows, and stops the Api (which ends the program).
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private const int NotificationMilliseconds = 10000;
    private const string IconResourceName = "appicon.ico";
    private static readonly IReadOnlyDictionary<DatabaseRefusal, TrayServerState> CatalogRefusalStates = new Dictionary<DatabaseRefusal, TrayServerState>
    {
        [DatabaseRefusal.OtherKindOfDatabase] = TrayServerState.CatalogOfAnotherKind,
        [DatabaseRefusal.OlderThanMigrations] = TrayServerState.CatalogTooOld,
        [DatabaseRefusal.MigratedByNewerBuild] = TrayServerState.CatalogFromNewerVersion
    };

    private readonly string[] _settingArguments;
    private readonly WindowsStartupEntry _startupEntry;
    private readonly string? _desktopAppPath;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _startWithWindowsItem;
    private readonly Icon _icon;
    private readonly NotifyIcon _notifyIcon;
    private readonly SynchronizationContext _uiContext;
    private readonly Task<ApiServer?> _startTask;

    /// <param name="settingArguments">The Api's "--key=value" settings.</param>
    /// <param name="startupEntry">The entry that starts the tray program with Windows.</param>
    /// <param name="desktopAppPath">The desktop app's program, or null when the tray program does not know it.</param>
    /// <exception cref="InvalidOperationException">Created on a thread without a Windows Forms message loop.</exception>
    public TrayApplicationContext(string[] settingArguments, WindowsStartupEntry startupEntry, string? desktopAppPath)
    {
        _settingArguments = settingArguments;
        _startupEntry = startupEntry;
        _desktopAppPath = desktopAppPath;

        ToolStripMenuItem openDesktopAppItem = new ToolStripMenuItem(DisplayableText.Tray.OpenDesktopApp, null, OnOpenDesktopAppClicked);
        openDesktopAppItem.Enabled = desktopAppPath is not null;
        openDesktopAppItem.Font = new Font(openDesktopAppItem.Font, FontStyle.Bold);
        _startWithWindowsItem = new ToolStripMenuItem(DisplayableText.Tray.StartWithWindows, null, OnStartWithWindowsClicked);
        ToolStripMenuItem stopItem = new ToolStripMenuItem(DisplayableText.Tray.Stop, null, OnStopClicked);
        _menu = new ContextMenuStrip();
        _menu.Items.AddRange([openDesktopAppItem, _startWithWindowsItem, new ToolStripSeparator(), stopItem]);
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
        _startTask = Task.Run(StartServerAsync);
    }

    /// <summary>
    /// Stop the Api and release it, once the program's message loop has ended.
    /// Nothing happens when it never started.
    /// </summary>
    public async Task ShutDownServerAsync()
    {
        ApiServer? server = await _startTask;
        if (server is null)
            return;

        await server.StopAsync(CancellationToken.None);
        await server.DisposeAsync();
    }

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

    private async Task<ApiServer?> StartServerAsync()
    {
        ApiServer server;
        try
        {
            server = ApiServer.Factory.CreateIn(AppContext.BaseDirectory, _settingArguments);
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
            await server.DisposeAsync();
            ShowState(IsPortInUse(exception) ? TrayServerState.PortInUse : TrayServerState.CouldNotStart, port);

            return null;
        }

        // The catalog is opened now, not at the first request, so a refused one shows on the icon before an app runs into it.
        DatabaseRefusal? catalogRefusal = await CheckCatalogAsync(server);
        ShowState(catalogRefusal is null ? TrayServerState.Running : CatalogRefusalStates[catalogRefusal.Value], port);

        return server;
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
        switch (state)
        {
            case TrayServerState.Starting:
                _notifyIcon.Text = DisplayableText.Tray.Starting;
                break;
            case TrayServerState.Running:
                _notifyIcon.Text = DisplayableText.Tray.Running(port);
                break;
            case TrayServerState.PortInUse:
                _notifyIcon.Text = DisplayableText.Tray.PortInUse(port);
                ShowError(DisplayableText.Tray.StartFailedTitle, DisplayableText.Tray.PortInUseDetail(port));
                break;
            case TrayServerState.CouldNotStart:
                _notifyIcon.Text = DisplayableText.Tray.CouldNotStart;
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
            _notifyIcon.Text = DisplayableText.Tray.CatalogUnavailable;
            ShowError(DisplayableText.Tray.CatalogUnavailableTitle, detail);
        }
    }

    private void ShowError(string title, string text) =>
        _notifyIcon.ShowBalloonTip(NotificationMilliseconds, title, text, ToolTipIcon.Error);

    private void OnMenuOpening(object? sender, CancelEventArgs e) =>
        _startWithWindowsItem.Checked = _startupEntry.IsRegistered();

    private void OnOpenDesktopAppClicked(object? sender, EventArgs e)
    {
        if (_desktopAppPath is null)
            return;

        try
        {
            Process.Start(new ProcessStartInfo(_desktopAppPath) { UseShellExecute = true });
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
