using Android.Content;
using Android.Content.PM;
using Microsoft.Maui.ApplicationModel;
using RikkaShizuku = Rikka.Shizuku.Shizuku;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

/// <summary>
/// Tracks the Shizuku connection: whether Shizuku is installed and running, and whether this app has permission.
/// Exposes a single <see cref="State"/> and raises <see cref="StateChanged"/> whenever it changes.
/// </summary>
public sealed class ShizukuService
{
    public const string ShizukuPackageName = "moe.shizuku.privileged.api";

    private const string PlayStoreUri = $"market://details?id={ShizukuPackageName}";
    private const string GitHubReleasesUri = "https://github.com/RikkaApps/Shizuku/releases";
    private const int PermissionRequestCode = 7001;

    // The Java side keeps these alive, but holding a managed reference makes that explicit.
    private readonly BinderReceivedListener _binderReceivedListener;
    private readonly BinderDeadListener _binderDeadListener;
    private readonly RequestPermissionResultListener _requestPermissionResultListener;

    private readonly Lock _permissionRequestLock = new();

    private volatile ShizukuState _state;
    private volatile bool _permissionDeniedByUser;
    private TaskCompletionSource<bool>? _permissionRequest;

    public ShizukuService()
    {
        _binderReceivedListener = new BinderReceivedListener(this);
        _binderDeadListener = new BinderDeadListener(this);
        _requestPermissionResultListener = new RequestPermissionResultListener(this);

        // Register first, then evaluate: if the binder arrives in between, the listener triggers another refresh.
        RikkaShizuku.AddBinderReceivedListener(_binderReceivedListener);
        RikkaShizuku.AddBinderDeadListener(_binderDeadListener);
        RikkaShizuku.AddRequestPermissionResultListener(_requestPermissionResultListener);

        _state = DetermineState();
    }

    /// <summary>
    /// The current Shizuku state.
    /// </summary>
    public ShizukuState State => _state;

    /// <summary>
    /// Raised when <see cref="State"/> changes.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// Re-check Shizuku's state and raise <see cref="StateChanged"/> if it changed.
    /// </summary>
    public void RefreshState()
    {
        if (MainThread.IsMainThread)
        {
            UpdateState();
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(UpdateState);
        }
    }

    /// <summary>
    /// Ask Shizuku for permission.
    /// Completes with true when granted, false when denied or not possible right now (Shizuku not running, or not installed).
    /// </summary>
    public Task<bool> RequestPermissionAsync()
    {
        TaskCompletionSource<bool> permissionRequest;

        lock (_permissionRequestLock)
        {
            if (_state == ShizukuState.Ready)
                return Task.FromResult(true);

            if (_state != ShizukuState.PermissionRequired && _state != ShizukuState.PermissionDenied)
                return Task.FromResult(false);

            if (_permissionRequest is not null && !_permissionRequest.Task.IsCompleted)
                return _permissionRequest.Task;

            permissionRequest = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _permissionRequest = permissionRequest;
        }

        try
        {
            RikkaShizuku.RequestPermission(PermissionRequestCode);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuService)}] Requesting permission failed: {exception.Message}");
            permissionRequest.TrySetResult(false);
            RefreshState();
        }

        return permissionRequest.Task;
    }

    /// <summary>
    /// Bring the user to Shizuku so they can tap Start (there is no way to start its service programmatically).
    /// If Shizuku is not installed, opens its Play Store listing, or its GitHub releases page when there is no Play Store.
    /// </summary>
    /// <exception cref="InvalidOperationException">Shizuku is already ready.</exception>
    public ShizukuLaunchTarget OpenShizuku()
    {
        if (_state == ShizukuState.Ready)
            throw new InvalidOperationException("Shizuku is already ready, there is nothing to open.");

        Context context = Platform.AppContext;

        // Needs the <queries> entry for Shizuku's package in the manifest; without it this returns null on Android 11+.
        Intent? launchIntent = context.PackageManager?.GetLaunchIntentForPackage(ShizukuPackageName);
        if (launchIntent is not null)
        {
            launchIntent.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(launchIntent);
            return ShizukuLaunchTarget.ShizukuApp;
        }

        if (TryStartViewIntent(context, PlayStoreUri))
            return ShizukuLaunchTarget.PlayStore;

        if (TryStartViewIntent(context, GitHubReleasesUri))
            return ShizukuLaunchTarget.GitHubReleases;

        return ShizukuLaunchTarget.None;
    }

    private static bool TryStartViewIntent(Context context, string uri)
    {
        try
        {
            Intent intent = new Intent(Intent.ActionView, Android.Net.Uri.Parse(uri));
            intent.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(intent);
            return true;
        }
        catch (ActivityNotFoundException)
        {
            return false;
        }
    }

    private void UpdateState()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        ShizukuState newState = DetermineState();
        if (newState == ShizukuState.Ready)
            _permissionDeniedByUser = false;

        if (newState == _state)
            return;

        System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuService)}] State changed: {_state} -> {newState}");
        _state = newState;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private ShizukuState DetermineState()
    {
        try
        {
            if (RikkaShizuku.PingBinder())
            {
                if (RikkaShizuku.CheckSelfPermission() == (int)Permission.Granted)
                    return ShizukuState.Ready;

                bool denied = _permissionDeniedByUser || RikkaShizuku.ShouldShowRequestPermissionRationale();
                return denied ? ShizukuState.PermissionDenied : ShizukuState.PermissionRequired;
            }
        }
        catch (Exception exception)
        {
            // The binder can die between the ping and the next call; treat that as "not running".
            System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuService)}] Checking Shizuku failed: {exception.Message}");
        }

        return IsShizukuInstalled() ? ShizukuState.NotRunning : ShizukuState.NotInstalled;
    }

    private static bool IsShizukuInstalled()
    {
        // Needs the <queries> entry for Shizuku's package in the manifest; without it this returns null on Android 11+.
        return Platform.AppContext.PackageManager?.GetLaunchIntentForPackage(ShizukuPackageName) is not null;
    }

    private void HandlePermissionResult(int requestCode, int grantResult)
    {
        if (requestCode != PermissionRequestCode)
            return;

        bool granted = grantResult == (int)Permission.Granted;
        TaskCompletionSource<bool>? pendingRequest;

        lock (_permissionRequestLock)
        {
            if (!granted)
                _permissionDeniedByUser = true;

            pendingRequest = _permissionRequest;
        }

        pendingRequest?.TrySetResult(granted);
        RefreshState();
    }

    private sealed class BinderReceivedListener : Java.Lang.Object, RikkaShizuku.IOnBinderReceivedListener
    {
        private readonly ShizukuService _service;

        public BinderReceivedListener(ShizukuService service)
        {
            _service = service;
        }

        public void OnBinderReceived() =>
            _service.RefreshState();
    }

    private sealed class BinderDeadListener : Java.Lang.Object, RikkaShizuku.IOnBinderDeadListener
    {
        private readonly ShizukuService _service;

        public BinderDeadListener(ShizukuService service)
        {
            _service = service;
        }

        public void OnBinderDead() =>
            _service.RefreshState();
    }

    private sealed class RequestPermissionResultListener : Java.Lang.Object, RikkaShizuku.IOnRequestPermissionResultListener
    {
        private readonly ShizukuService _service;

        public RequestPermissionResultListener(ShizukuService service)
        {
            _service = service;
        }

        public void OnRequestPermissionResult(int requestCode, int grantResult) =>
            _service.HandlePermissionResult(requestCode, grantResult);
    }
}
