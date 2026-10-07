namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// How an <see cref="HttpClient"/> reports an Api it cannot reach, which depends on the platform's HTTP handler.
/// </summary>
public enum ConnectionFailurePlatform
{
    #region Desktop

    /// <summary>
    /// Windows (and these tests): an <see cref="HttpRequestException"/>.
    /// </summary>
    Windows = 10,

    #endregion

    #region Mobile

    /// <summary>
    /// Android: a <see cref="System.Net.WebException"/> around Java's ConnectException.
    /// </summary>
    Android = 20

    #endregion
}
