using System.Diagnostics.CodeAnalysis;
using System.Net.Sockets;
using System.Runtime.Versioning;
using Android.Content;
using Android.Net.Nsd;
using AzurLaneModManager.Core;
using AzurLaneModManager.Core.Discovery;
using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Core.Requests;
using Microsoft.Maui.Storage;

namespace AzurLaneModManager.MobileApp.ApiIntegration;

public enum ApiDiscoveryState
{
    #region Not started

    NotStarted = 10,

    #endregion

    #region Running

    Searching = 20,

    #endregion

    #region Finished

    Found = 30,
    NotFound = 31

    #endregion
}

/// <summary>
/// An Api found on the local network.
/// </summary>
public sealed class DiscoveredApi
{
    public string Name { get; }

    public Uri BaseUri { get; }

    public DiscoveredApi(string name, Uri baseUri)
    {
        Name = name;
        BaseUri = baseUri;
    }
}

/// <summary>
/// Finds the Api on the local network by itself: the Api advertises an mDNS/DNS-SD service and Android's
/// <see cref="NsdManager"/> browses for it. A found service is only accepted after the address answered like the Api.
/// </summary>
public sealed class ApiDiscoveryService
{
    private const string SavedAddressKey = "ApiAddress";

    // A few at a time: every address that does not answer ends in an exception, and hundreds of those at once starve the
    // thread pool, which made the rest of the app (the mod library's database read) wait seconds for a thread.
    private const int ScanParallelism = 16;

    private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan VerifyTimeout = TimeSpan.FromSeconds(3);
    // mDNS gets a head start; the scan of the whole subnet only runs when it found nothing by then (the gateway is asked at once).
    private static readonly TimeSpan ScanDelay = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ScanAnswerTimeout = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan ScanConnectTimeout = TimeSpan.FromMilliseconds(500);

    private readonly IEventBus _eventBus;
    private readonly NsdManager _nsdManager;
    private readonly HttpClient _httpClient = new() { Timeout = VerifyTimeout };
    private readonly HttpClient _scanHttpClient = new() { Timeout = ScanAnswerTimeout };
    private readonly Lock _lock = new();
    private readonly Queue<NsdServiceInfo> _servicesToResolve = new();
    private DiscoveryListener? _discoveryListener;
    private bool _isResolving;
    private int _searchId;
    // Changed under the lock, read without it: each is a single value, and a reader that sees a new state before the
    // matching Api (or the other way round) only shows the change a moment late.
    private volatile ApiDiscoveryState _state = ApiDiscoveryState.NotStarted;
    private volatile DiscoveredApi? _api;

    public ApiDiscoveryService(IEventBus eventBus)
    {
        _eventBus = eventBus;
        _nsdManager = (NsdManager)(Android.App.Application.Context.GetSystemService(Context.NsdService)
            ?? throw new InvalidOperationException("Android has no network service discovery."));
    }

    public ApiDiscoveryState State => _state;

    public DiscoveredApi? Api => _api;

    /// <summary>
    /// Start (or restart) looking for the Api. Gives up with <see cref="ApiDiscoveryState.NotFound"/> after a while.
    /// </summary>
    public void Start()
    {
        int searchId;

        lock (_lock)
        {
            StopDiscovery();
            _servicesToResolve.Clear();
            _isResolving = false;
            _api = null;
            _state = ApiDiscoveryState.Searching;
            searchId = ++_searchId;

            _discoveryListener = new DiscoveryListener(this, searchId);
            _nsdManager.DiscoverServices(ApiDiscovery.ServiceType, NsdProtocol.DnsSd, _discoveryListener);
        }

        PublishStateChanged();
        RunInBackground(() => TrySavedAddressAsync(searchId), "Trying the saved address");
        RunInBackground(() => AskGatewaysAsync(searchId), "Asking the gateway");
        RunInBackground(() => ScanLocalNetworkAsync(searchId), "Scanning the local network");
        RunInBackground(() => GiveUpAfterTimeoutAsync(searchId), "Giving up the search");
    }

    // Starts work that nobody waits for. A failure is logged, and does not disappear with the task.
    private static void RunInBackground(Func<Task> work, string description)
    {
        Task.Run(WorkOrLogAsync);

        async Task WorkOrLogAsync()
        {
            try
            {
                await work();
            }
            catch (Exception exception)
            {
                Android.Util.Log.Error(nameof(ApiDiscoveryService), $"{description} failed: {exception}");
            }
        }
    }

    private async Task GiveUpAfterTimeoutAsync(int searchId)
    {
        await Task.Delay(SearchTimeout);

        lock (_lock)
        {
            if (searchId != _searchId || _state != ApiDiscoveryState.Searching)
                return;

            StopDiscovery();
            _state = ApiDiscoveryState.NotFound;
        }

        PublishStateChanged();
    }

    private void PublishStateChanged() =>
        _eventBus.Publish(new ApiDiscoveryStateChanged(_state, _api));

    // The caller holds the lock.
    private void StopDiscovery()
    {
        if (_discoveryListener is null)
            return;

        try
        {
            _nsdManager.StopServiceDiscovery(_discoveryListener);
        }
        catch (Java.Lang.IllegalArgumentException)
        {
            // Discovery was not running any more (it failed to start, or already stopped).
        }

        _discoveryListener = null;
    }

    private void OnServiceFound(int searchId, NsdServiceInfo serviceInfo)
    {
        lock (_lock)
        {
            if (searchId != _searchId)
                return;

            _servicesToResolve.Enqueue(serviceInfo);
        }

        ResolveNext(searchId);
    }

    // Android resolves one service at a time.
    private void ResolveNext(int searchId)
    {
        NsdServiceInfo serviceInfo;

        lock (_lock)
        {
            if (searchId != _searchId || _isResolving || !_servicesToResolve.TryDequeue(out NsdServiceInfo? next))
                return;

            _isResolving = true;
            serviceInfo = next;
        }

        // ResolveService is deprecated from Android 34, where RegisterServiceInfoCallback replaces it; the app supports
        // Android 12 (API 32) and up, so each is used only on the versions that have it.
        if (OperatingSystem.IsAndroidVersionAtLeast(34))
            _nsdManager.RegisterServiceInfoCallback(serviceInfo, Android.App.Application.Context.MainExecutor!, new ServiceInfoCallback(this, searchId, _nsdManager));
        else
            _nsdManager.ResolveService(serviceInfo, new ResolveListener(this, searchId));
    }

    private void OnResolved(int searchId, NsdServiceInfo serviceInfo) =>
        RunInBackground(() => VerifyAsync(searchId, serviceInfo), "Verifying the found service");

    private void OnResolveFinished(int searchId)
    {
        lock (_lock)
        {
            if (searchId != _searchId)
                return;

            _isResolving = false;
        }

        ResolveNext(searchId);
    }

    /// <summary>
    /// Use an address typed in by the user (for example "192.168.1.20" or "192.168.1.20:5050"), for networks where the
    /// automatic search cannot work. The address is remembered when it answers like the Api. Returns whether it did.
    /// </summary>
    public async Task<bool> UseAddressAsync(string address)
    {
        if (!TryParseAddress(address, out Uri? baseUri))
            return false;

        if (!await AnswersLikeApiAsync(baseUri))
            return false;

        SetFound(null, AppIdentity.Name, baseUri, "typed address");
        Preferences.Default.Set(SavedAddressKey, baseUri.ToString());
        return true;
    }

    /// <summary>
    /// The address the user typed in last time, when there is one.
    /// </summary>
    public string? SavedAddress => Preferences.Default.Get<string?>(SavedAddressKey, null);

    private async Task TrySavedAddressAsync(int searchId)
    {
        if (SavedAddress is not string saved || !Uri.TryCreate(saved, UriKind.Absolute, out Uri? baseUri))
            return;

        if (await AnswersLikeApiAsync(baseUri))
            SetFound(searchId, AppIdentity.Name, baseUri, "saved address");
    }

    // With a search id the result only counts while that search is still the current one.
    private void SetFound(int? searchId, string name, Uri baseUri, string route)
    {
        lock (_lock)
        {
            // Once one answer is accepted the search id moves on, so the other answers that arrive after it are ignored.
            if (searchId is not null && searchId != _searchId)
                return;

            Android.Util.Log.Info(nameof(ApiDiscoveryService), $"Found '{name}' at {baseUri} ({route}).");

            StopDiscovery();
            _searchId++;
            _api = new DiscoveredApi(name, baseUri);
            _state = ApiDiscoveryState.Found;
        }

        PublishStateChanged();
    }

    // The first part of the fallback for when mDNS cannot reach the Api (an emulator, or a router that blocks multicast): ask
    // the gateway at once. On an emulator that is the host computer, and it is only two or three addresses, so there is no
    // reason to wait for mDNS first.
    private Task AskGatewaysAsync(int searchId) =>
        AskAddressesAsync(searchId, GetGatewayAddresses(), "gateway");

    // The rest of the fallback: ask every other address of the phone's own subnet, once mDNS has had its head start.
    private async Task ScanLocalNetworkAsync(int searchId)
    {
        await Task.Delay(ScanDelay);

        lock (_lock)
        {
            if (searchId != _searchId || _state != ApiDiscoveryState.Searching)
                return;
        }

        List<string> addresses = GetSubnetAddresses(GetGatewayAddresses());
        Android.Util.Log.Info(nameof(ApiDiscoveryService), $"mDNS found nothing yet, asking {addresses.Count} more addresses on the local network.");

        await AskAddressesAsync(searchId, addresses, "network scan");
    }

    private async Task AskAddressesAsync(int searchId, List<string> addresses, string route)
    {
        List<Uri> candidates = addresses.Select(address => new Uri($"http://{address}:{ApiDiscovery.DefaultPort}")).ToList();

        using SemaphoreSlim limit = new(ScanParallelism);
        await Task.WhenAll(candidates.Select(AskCandidateAsync));

        async Task AskCandidateAsync(Uri candidate)
        {
            await limit.WaitAsync();
            try
            {
                lock (_lock)
                {
                    if (searchId != _searchId || _state != ApiDiscoveryState.Searching)
                        return;
                }

                // A plain connect first: only an address with the port open gets the (much heavier) HTTP request.
                if (await IsPortOpenAsync(candidate) && await AnswersLikeApiAsync(candidate, _scanHttpClient, logFailure: false))
                    SetFound(searchId, AppIdentity.Name, candidate, route);
            }
            finally
            {
                limit.Release();
            }
        }
    }

    private static Android.Net.LinkProperties? GetLinkProperties()
    {
        Android.Net.ConnectivityManager? connectivityManager = (Android.Net.ConnectivityManager?)Android.App.Application.Context.GetSystemService(Context.ConnectivityService);

        return connectivityManager?.GetLinkProperties(connectivityManager.ActiveNetwork);
    }

    private static List<string> GetGatewayAddresses()
    {
        List<string> gateways = [];

        foreach (Android.Net.RouteInfo route in GetLinkProperties()?.Routes ?? [])
        {
            if (route.IsDefaultRoute && route.Gateway is Java.Net.Inet4Address gateway && gateway.HostAddress is string gatewayAddress)
                gateways.Add(gatewayAddress);
        }

        return gateways;
    }

    // The other addresses of the phone's own subnet, without the ones given (at most a /24: a bigger network is not scanned whole).
    private static List<string> GetSubnetAddresses(List<string> excluded)
    {
        List<string> addresses = [];

        foreach (Android.Net.LinkAddress linkAddress in GetLinkProperties()?.LinkAddresses ?? [])
        {
            if (linkAddress.Address is not Java.Net.Inet4Address own || own.GetAddress() is not byte[] octets || octets.Length != 4)
                continue;

            for (int host = 1; host < 255; host++)
            {
                string address = $"{octets[0]}.{octets[1]}.{octets[2]}.{host}";
                if (address != own.HostAddress && !excluded.Contains(address) && !addresses.Contains(address))
                    addresses.Add(address);
            }
        }

        return addresses;
    }

    private static async Task<bool> IsPortOpenAsync(Uri baseUri)
    {
        using CancellationTokenSource timeout = new(ScanConnectTimeout);
        using TcpClient client = new();

        try
        {
            await client.ConnectAsync(baseUri.Host, baseUri.Port, timeout.Token);
            return true;
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException)
        {
            // Nothing listens there, or nothing answered in time.
            return false;
        }
    }

    private Task<bool> AnswersLikeApiAsync(Uri baseUri) =>
        AnswersLikeApiAsync(baseUri, _httpClient, logFailure: true);

    private static async Task<bool> AnswersLikeApiAsync(Uri baseUri, HttpClient httpClient, bool logFailure)
    {
        try
        {
            using HttpRequestMessage request = new GetIdentityRequest().ToHttpRequest(baseUri);
            using HttpResponseMessage response = await httpClient.SendAsync(request);

            return response.IsSuccessStatusCode && await response.Content.ReadAsStringAsync() == AppIdentity.Name;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Another device, nothing there, or a firewall in the way.
            if (logFailure)
                Android.Util.Log.Warn(nameof(ApiDiscoveryService), $"{baseUri} did not answer like the Api: {exception.Message}");

            return false;
        }
    }

    private static bool TryParseAddress(string address, [NotNullWhen(true)] out Uri? baseUri)
    {
        baseUri = null;

        string text = address.Trim();
        if (text.Length == 0)
            return false;

        if (!text.Contains("://"))
            text = $"http://{text}";

        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? parsed) || parsed.Scheme != Uri.UriSchemeHttp)
            return false;

        // Without a typed port the default one is used (an http address would otherwise mean port 80).
        bool hasPort = text[(text.IndexOf("://", StringComparison.Ordinal) + 3)..].Contains(':');
        baseUri = new UriBuilder(Uri.UriSchemeHttp, parsed.Host, hasPort ? parsed.Port : ApiDiscovery.DefaultPort).Uri;
        return true;
    }

    // Only IPv4: an IPv6 address needs brackets in a URL, and a link-local one a scope.
    private static List<string> GetIPv4Addresses(NsdServiceInfo serviceInfo)
    {
        // Android 14 lists every address of the computer; before that there is only one.
        IEnumerable<Java.Net.InetAddress?> addresses = OperatingSystem.IsAndroidVersionAtLeast(34)
            ? serviceInfo.HostAddresses?.Cast<Java.Net.InetAddress?>() ?? []
            : [serviceInfo.Host];

        return addresses
            .OfType<Java.Net.Inet4Address>()
            .Select(address => address.HostAddress)
            .OfType<string>()
            .ToList();
    }

    private async Task VerifyAsync(int searchId, NsdServiceInfo serviceInfo)
    {
        try
        {
            // A computer can advertise several addresses (a virtual adapter's can be among them), so every one is tried.
            foreach (string address in GetIPv4Addresses(serviceInfo))
            {
                Uri baseUri = new($"http://{address}:{serviceInfo.Port}");
                if (await AnswersLikeApiAsync(baseUri))
                {
                    SetFound(searchId, serviceInfo.ServiceName ?? AppIdentity.Name, baseUri, "mDNS");
                    return;
                }
            }
        }
        finally
        {
            OnResolveFinished(searchId);
        }
    }

    private sealed class DiscoveryListener : Java.Lang.Object, NsdManager.IDiscoveryListener
    {
        private readonly ApiDiscoveryService _owner;
        private readonly int _searchId;

        public DiscoveryListener(ApiDiscoveryService owner, int searchId)
        {
            _owner = owner;
            _searchId = searchId;
        }

        public void OnServiceFound(NsdServiceInfo? serviceInfo)
        {
            if (serviceInfo is not null)
                _owner.OnServiceFound(_searchId, serviceInfo);
        }

        public void OnServiceLost(NsdServiceInfo? serviceInfo)
        {
        }

        public void OnDiscoveryStarted(string? serviceType)
        {
        }

        public void OnDiscoveryStopped(string? serviceType)
        {
        }

        public void OnStartDiscoveryFailed(string? serviceType, NsdFailure errorCode)
        {
            Android.Util.Log.Warn(nameof(ApiDiscoveryService), $"Starting discovery failed: {errorCode}");
        }

        public void OnStopDiscoveryFailed(string? serviceType, NsdFailure errorCode)
        {
        }
    }

    private sealed class ResolveListener : Java.Lang.Object, NsdManager.IResolveListener
    {
        private readonly ApiDiscoveryService _owner;
        private readonly int _searchId;

        public ResolveListener(ApiDiscoveryService owner, int searchId)
        {
            _owner = owner;
            _searchId = searchId;
        }

        public void OnServiceResolved(NsdServiceInfo? serviceInfo)
        {
            if (serviceInfo is null)
                _owner.OnResolveFinished(_searchId);
            else
                _owner.OnResolved(_searchId, serviceInfo);
        }

        public void OnResolveFailed(NsdServiceInfo? serviceInfo, NsdFailure errorCode)
        {
            Android.Util.Log.Warn(nameof(ApiDiscoveryService), $"Resolving {serviceInfo?.ServiceName} failed: {errorCode}");
            _owner.OnResolveFinished(_searchId);
        }
    }

    // Resolves a service on Android 34 and up. Android may report the same service again when it changes; only the first
    // answer counts, after which the callback is unregistered.
    [SupportedOSPlatform("android34.0")]
    private sealed class ServiceInfoCallback : Java.Lang.Object, NsdManager.IServiceInfoCallback
    {
        private readonly ApiDiscoveryService _owner;
        private readonly int _searchId;
        private readonly NsdManager _nsdManager;
        private bool _isFinished;

        public ServiceInfoCallback(ApiDiscoveryService owner, int searchId, NsdManager nsdManager)
        {
            _owner = owner;
            _searchId = searchId;
            _nsdManager = nsdManager;
        }

        public void OnServiceUpdated(NsdServiceInfo serviceInfo)
        {
            if (Finish())
                _owner.OnResolved(_searchId, serviceInfo);
        }

        public void OnServiceLost()
        {
            if (Finish())
                _owner.OnResolveFinished(_searchId);
        }

        public void OnServiceInfoCallbackRegistrationFailed(NsdFailure errorCode)
        {
            Android.Util.Log.Warn(nameof(ApiDiscoveryService), $"Resolving a service failed: {errorCode}");

            if (Finish())
                _owner.OnResolveFinished(_searchId);
        }

        public void OnServiceInfoCallbackUnregistered()
        {
        }

        // Returns whether this was the first answer; the callback is unregistered by then.
        private bool Finish()
        {
            if (_isFinished)
                return false;

            _isFinished = true;

            try
            {
                _nsdManager.UnregisterServiceInfoCallback(this);
            }
            catch (Java.Lang.IllegalArgumentException)
            {
                // The registration failed, so there is nothing to unregister.
            }

            return true;
        }
    }
}
