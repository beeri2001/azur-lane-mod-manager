using System.Net;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiSearch.Identity;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

/// <summary>
/// Where the desktop app looks for the Api on its own PC, and how long each part of the search takes.
/// </summary>
public sealed class ApiSearchSettings
{
    /// <summary>
    /// The address of an Api on this PC, where the shipped Api listens too.
    /// </summary>
    public Uri LocalBaseUri { get; }

    /// <summary>
    /// How long an address gets to answer whether it is the Api.
    /// </summary>
    public TimeSpan VerifyTimeout { get; }

    /// <summary>
    /// How long the network is asked for advertised Apis.
    /// </summary>
    public TimeSpan NetworkSearchTime { get; }

    /// <summary>
    /// How long a started Api gets to answer.
    /// </summary>
    public TimeSpan StartTimeout { get; }

    public ApiSearchSettings(Uri localBaseUri, TimeSpan verifyTimeout, TimeSpan networkSearchTime, TimeSpan startTimeout)
    {
        LocalBaseUri = localBaseUri;
        VerifyTimeout = verifyTimeout;
        NetworkSearchTime = networkSearchTime;
        StartTimeout = startTimeout;
    }

    public static class Factory
    {
        /// <summary>
        /// The search the desktop app runs: the Api's default port on this PC, the usual time for an address to answer, a few seconds on the network, and time for the
        ///  shipped Api to open its database.
        /// This PC is asked at its IPv4 address rather than "localhost": Windows tries both of localhost's addresses one after the other and waits a while on each when
        ///  nothing listens, and the Api listens on both.
        /// </summary>
        public static ApiSearchSettings ForThisPc() =>
            new ApiSearchSettings(
                new UriBuilder(Uri.UriSchemeHttp, IPAddress.Loopback.ToString(), ApiDiscovery.DefaultPort).Uri,
                ApiIdentityChecker.DefaultTimeout,
                TimeSpan.FromSeconds(3),
                TimeSpan.FromSeconds(20));
    }
}
