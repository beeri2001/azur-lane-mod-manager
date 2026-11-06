namespace AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

/// <summary>
/// Asks the local network which Apis advertise themselves.
/// </summary>
public interface IApiNetworkBrowser
{
    /// <summary>
    /// Listen for <paramref name="duration"/>, and return the base addresses the advertising Apis gave, in the order they answered.
    /// An address is not checked: it may be one the desktop app cannot reach.
    /// </summary>
    Task<IReadOnlyList<Uri>> BrowseAsync(TimeSpan duration, CancellationToken cancellationToken);
}
