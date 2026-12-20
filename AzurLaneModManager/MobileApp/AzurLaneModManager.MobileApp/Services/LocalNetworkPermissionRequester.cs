using AzurLaneModManager.MobileApp.ApiIntegration;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Asks the user for the <see cref="LocalNetworkPermission"/>, in Android's own window.
/// </summary>
public sealed class LocalNetworkPermissionRequester
{
    private readonly LocalNetworkPermission _permission;

    public LocalNetworkPermissionRequester(LocalNetworkPermission permission)
    {
        _permission = permission;
    }

    /// <summary>
    /// Ask for the permission; nothing shows when the app has it already, or when the user denied it before.
    /// </summary>
    public async Task RequestAsync()
    {
        if (_permission.IsGranted)
            return;

        // Android wants an explanation only after a first denial.
        // A second denial is final, so that request is left to the user (RequestAgainAsync).
        PlatformPermission platformPermission = new(_permission);
        if (!platformPermission.ShouldShowRationale())
            await platformPermission.RequestAsync();
    }

    /// <summary>
    /// Ask for the permission again, after the user denied it.
    /// Opens the app's page in Android's settings when Android no longer asks.
    /// </summary>
    public async Task RequestAgainAsync()
    {
        if (_permission.IsGranted)
            return;

        // Android wants an explanation before it asks a second time, and no longer wants one once it stopped asking.
        // So when it wants none before and after the request, it most likely showed no window.
        // The exception is a window closed without an answer, which does not count as a denial: the settings then open although Android would still ask.
        PlatformPermission platformPermission = new(_permission);
        bool wantedRationaleBefore = platformPermission.ShouldShowRationale();
        await platformPermission.RequestAsync();

        if (!_permission.IsGranted && !wantedRationaleBefore && !platformPermission.ShouldShowRationale())
            AppInfo.ShowSettingsUI();
    }

    private sealed class PlatformPermission : Permissions.BasePlatformPermission
    {
        private readonly LocalNetworkPermission _permission;

        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            Array.ConvertAll(_permission.RequiredPermissions, permission => (permission, true));

        public PlatformPermission(LocalNetworkPermission permission)
        {
            _permission = permission;
        }
    }
}
