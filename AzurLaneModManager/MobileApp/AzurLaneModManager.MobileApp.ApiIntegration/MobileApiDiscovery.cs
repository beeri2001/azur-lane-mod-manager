using System.Net.Sockets;
using System.Runtime.Versioning;
using Android.Content;
using Android.Net.Nsd;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiSearch.Addresses;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.MobileApp.ApiIntegration;

/// <summary>
/// Finds the Api on the local network by itself: the Api advertises an mDNS/DNS-SD service and Android's <see cref="NsdManager"/> browses for it.
/// A found service is only accepted after the address answered like the Api, and an Api built from another commit is not used (<see cref="ApiDiscoveryState.OtherVersion"/>).
/// </summary>
public sealed class MobileApiDiscovery : IApiDiscovery
{
    // A few at a time: every address that does not answer ends in an exception, and hundreds of those at once starve the thread pool, which made the rest of the app
    //  (the mod library's database read) wait seconds for a thread.
    private const int ScanParallelism = 16;

    private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(20);
    // mDNS gets a head start; the scan of the whole subnet only runs when it found nothing by then (the gateway is asked at once).
    private static readonly TimeSpan ScanDelay = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ScanAnswerTimeout = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan ScanConnectTimeout = TimeSpan.FromMilliseconds(500);

    private readonly ApiSearchState _searchState;
    private readonly SavedApiAddress _savedAddress;
    private readonly ApiIdentityChecker _identityChecker;
    private readonly ApiBuildChecker _buildChecker;
    private readonly ApiConnectionCheck _connectionCheck;
    private readonly LocalNetworkPermission _localNetworkPermission;
    private readonly NsdManager _nsdManager;
    // Guards Android's discovery and the queue of services to resolve; the search's own state is in the ApiSearchState.
    private readonly Lock _lock = new();
    private readonly Queue<NsdServiceInfo> _servicesToResolve = new();
    private DiscoveryListener? _discoveryListener;
    private bool _isResolving;
    // The search in which an Api of another build answered, and the first one that did; the search ends as the other version when no Api of the app's own build answers
    //  before it gives up.
    private int _otherBuildSearchId = -1;
    private DiscoveredApi? _otherBuildApi;

    public MobileApiDiscovery(
        ApiSearchState searchState,
        SavedApiAddress savedAddress,
        ApiIdentityChecker identityChecker,
        ApiBuildChecker buildChecker,
        ApiConnectionCheck connectionCheck,
        LocalNetworkPermission localNetworkPermission,
        IEventBus eventBus)
    {
        _searchState = searchState;
        _savedAddress = savedAddress;
        _identityChecker = identityChecker;
        _buildChecker = buildChecker;
        _connectionCheck = connectionCheck;
        _localNetworkPermission = localNetworkPermission;

        _nsdManager = (NsdManager)(Android.App.Application.Context.GetSystemService(Context.NsdService)
            ?? throw new InvalidOperationException("Android has no network service discovery."));

        // A request that can no longer reach the found Api (for example one restarted on another port) starts a new search.
        eventBus.Subscribe<ApiConnectionLost>(_ => Start());
    }

    public ApiDiscoveryState State => _searchState.State;

    public DiscoveredApi? Api => _searchState.Api;

    public DiscoveredApi? AnsweringApi => _searchState.AnsweringApi;

    public Task CheckConnectionAsync() =>
        _connectionCheck.CheckAsync(ApiIdentityChecker.DefaultTimeout);

    /// <summary>
    /// Start (or restart) looking for the Api.
    /// Gives up with <see cref="ApiDiscoveryState.OtherVersion"/> once every address was asked and only Apis of another build answered, else after a while with
    ///  <see cref="ApiDiscoveryState.NotFound"/>.
    /// Without the <see cref="LocalNetworkPermission"/> only the saved address is asked, and the search otherwise ends with
    ///  <see cref="ApiDiscoveryState.PermissionRequired"/>.
    /// </summary>
    public void Start()
    {
        int searchId = _searchState.BeginSearch();
        bool isPermitted = _localNetworkPermission.IsGranted;

        lock (_lock)
        {
            // A Start that came after this one (or a typed address) overtook it already.
            // The discovery of the search before may still run, when the typed address came in between and found nothing of this search's to stop.
            if (!_searchState.IsCurrent(searchId))
            {
                StopFinishedDiscovery();
                return;
            }

            StopDiscovery();
            _servicesToResolve.Clear();
            _isResolving = false;

            if (isPermitted)
            {
                _discoveryListener = new DiscoveryListener(this, searchId);
                _nsdManager.DiscoverServices(ApiDiscovery.ServiceType, NsdProtocol.DnsSd, _discoveryListener);
            }
        }

        if (!isPermitted)
        {
            RunInBackground(() => AskSavedAddressOnlyAsync(searchId), "Asking the saved address");
            return;
        }

        RunInBackground(() => AskEveryAddressAsync(searchId), "Asking the addresses");
        RunInBackground(() => GiveUpAfterTimeoutAsync(searchId), "Giving up the search");
    }

    /// <summary>
    /// Search again when the last search ended with <see cref="ApiDiscoveryState.PermissionRequired"/> and the user has given the permission since; otherwise nothing happens.
    /// </summary>
    public void StartIfPermitted()
    {
        if (State == ApiDiscoveryState.PermissionRequired && _localNetworkPermission.IsGranted)
            Start();
    }

    /// <summary>
    /// Use an address typed in by the user (for example "192.168.1.20" or "192.168.1.20:36363"), for networks where the automatic search cannot work.
    /// The address is remembered when it answers like the Api.
    /// Returns whether it did; an Api of another build did too, but is not used (<see cref="ApiDiscoveryState.OtherVersion"/>).
    /// </summary>
    public async Task<bool> UseAddressAsync(string address)
    {
        // Remembered before the state changes, so whoever hears of the change already reads this address as the saved one.
        Uri? baseUri = await _savedAddress.TryUseAsync(address, ApiIdentityChecker.DefaultTimeout);
        if (baseUri is null)
        {
            Android.Util.Log.Warn(nameof(MobileApiDiscovery), $"The typed address '{address}' is not an address that answered like the Api.");
            return false;
        }

        ApiBuildMatch buildMatch = await _buildChecker.CompareAsync(baseUri, ApiIdentityChecker.DefaultTimeout);
        if (buildMatch == ApiBuildMatch.NoAnswer)
            return false;

        if (buildMatch == ApiBuildMatch.OtherBuild)
            _searchState.ReportOtherVersion(new DiscoveredApi(AppIdentity.Name, baseUri));
        else
            _searchState.ReportFound(new DiscoveredApi(AppIdentity.Name, baseUri));

        OnFound(AppIdentity.Name, baseUri, $"typed address, {buildMatch}");
        return true;
    }

    /// <summary>
    /// The address the user typed in last time, as they type one ("192.168.1.20:36363"), when there is one.
    /// </summary>
    public string? SavedAddress => _savedAddress.SavedForTyping;

    /// <summary>
    /// Forget the address the user typed in, and search for the Api by itself again.
    /// </summary>
    public void ForgetAddress()
    {
        _savedAddress.Forget();
        Start();
    }

    /// <summary>
    /// Whether <paramref name="baseUri"/> is the address the user typed in.
    /// </summary>
    public bool IsSavedAddress(Uri baseUri) =>
        _savedAddress.IsSaved(baseUri);

    // Starts work that nobody waits for.
    // A failure is logged, and does not disappear with the task.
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
                Android.Util.Log.Error(nameof(MobileApiDiscovery), $"{description} failed: {exception}");
            }
        }
    }

    // The saved address, the gateway and the rest of the subnet.
    // When all of them were asked and only an Api of another build answered, there is no reason to wait: one of the app's own build could only still be found by mDNS,
    //  on a port other than the default.
    private async Task AskEveryAddressAsync(int searchId)
    {
        await Task.WhenAll(TrySavedAddressAsync(searchId), AskGatewaysAsync(searchId), ScanLocalNetworkAsync(searchId));

        if (FindOtherBuild(searchId) is not null)
            GiveUp(searchId);
    }

    // Without the permission for the local network: the saved address may be outside it (a VPN), so it can still answer.
    private async Task AskSavedAddressOnlyAsync(int searchId)
    {
        await TrySavedAddressAsync(searchId);

        if (FindOtherBuild(searchId) is not null)
        {
            GiveUp(searchId);
            return;
        }

        // The user may have given the permission while the saved address was asked.
        if (_searchState.TryReportPermissionRequired(searchId))
            StartIfPermitted();
    }

    private async Task GiveUpAfterTimeoutAsync(int searchId)
    {
        await Task.Delay(SearchTimeout);
        GiveUp(searchId);
    }

    // Ends the search, when it is still the current one: as the other version when an Api of another build answered, otherwise as not found.
    private void GiveUp(int searchId)
    {
        DiscoveredApi? otherBuildApi = FindOtherBuild(searchId);
        bool isReported = otherBuildApi is not null ? _searchState.TryReportOtherVersion(searchId, otherBuildApi) : _searchState.TryReportNotFound(searchId);
        if (!isReported)
            return;

        lock (_lock)
            StopFinishedDiscovery();
    }

    // The first Api of another build that answered the search searchId, or null.
    private DiscoveredApi? FindOtherBuild(int searchId)
    {
        lock (_lock)
            return _otherBuildSearchId == searchId ? _otherBuildApi : null;
    }

    // The caller holds the lock; a later one of the same search does not replace the first.
    // An answer that arrives after its search was overtaken does not count, so it cannot replace the note of the search that runs.
    private void NoteOtherBuild(int searchId, DiscoveredApi otherBuildApi)
    {
        if (_otherBuildSearchId == searchId || !_searchState.IsCurrent(searchId))
            return;

        _otherBuildSearchId = searchId;
        _otherBuildApi = otherBuildApi;
    }

    // Only a discovery whose search no longer counts (finished or overtaken): a search that began since then runs its own.
    // The caller holds the lock.
    private void StopFinishedDiscovery()
    {
        if (_discoveryListener is not null && !_searchState.IsCurrent(_discoveryListener.SearchId))
            StopDiscovery();
    }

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
            if (!_searchState.IsCurrent(searchId))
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
            if (!_searchState.IsCurrent(searchId) || _isResolving || !_servicesToResolve.TryDequeue(out NsdServiceInfo? next))
                return;

            _isResolving = true;
            serviceInfo = next;
        }

        // ResolveService is deprecated from Android 34, where RegisterServiceInfoCallback replaces it; the app supports Android 12L (API 32) and up, so each is used only
        //  on the versions that have it.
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
            if (!_searchState.IsCurrent(searchId))
                return;

            _isResolving = false;
        }

        ResolveNext(searchId);
    }

    private async Task TrySavedAddressAsync(int searchId)
    {
        if (await _savedAddress.FindSavedApiAsync(ApiIdentityChecker.DefaultTimeout) is Uri baseUri)
            await SetFoundAsync(searchId, AppIdentity.Name, baseUri, "saved address");
    }

    // Only counts while the search is still the current one; the first answer that counts finishes it, so the others that arrive after it are ignored.
    // An Api of another build does not finish it: an old one (on another device) must not keep the app from its own, so it is only noted, for when the search gives up.
    // One that stopped answering since it was found does not count.
    private async Task SetFoundAsync(int searchId, string name, Uri baseUri, string route)
    {
        if (!_searchState.IsCurrent(searchId))
            return;

        ApiBuildMatch buildMatch = await _buildChecker.CompareAsync(baseUri, ApiIdentityChecker.DefaultTimeout);
        if (buildMatch == ApiBuildMatch.OtherBuild)
        {
            Android.Util.Log.Warn(nameof(MobileApiDiscovery), $"{baseUri} is the Api, but of another build ({route}).");
            lock (_lock)
                NoteOtherBuild(searchId, new DiscoveredApi(name, baseUri));
        }
        else if (buildMatch == ApiBuildMatch.SameBuild && _searchState.TryReportFound(searchId, new DiscoveredApi(name, baseUri)))
        {
            OnFound(name, baseUri, route);
        }
    }

    // The search that ended with this Api (or was overtaken by it) no longer needs its discovery.
    private void OnFound(string name, Uri baseUri, string route)
    {
        Android.Util.Log.Info(nameof(MobileApiDiscovery), $"Found '{name}' at {baseUri} ({route}).");

        lock (_lock)
            StopFinishedDiscovery();
    }

    // The first part of the fallback for when mDNS cannot reach the Api (an emulator, or a router that blocks multicast): ask the gateway at once.
    // On an emulator that is the host computer, and it is only two or three addresses, so there is no reason to wait for mDNS first.
    private Task AskGatewaysAsync(int searchId) =>
        AskAddressesAsync(searchId, GetGatewayAddresses(), "gateway");

    // The rest of the fallback: ask every other address of the phone's own subnet, once mDNS has had its head start.
    private async Task ScanLocalNetworkAsync(int searchId)
    {
        await Task.Delay(ScanDelay);

        if (!_searchState.IsCurrent(searchId))
            return;

        List<string> addresses = GetSubnetAddresses(GetGatewayAddresses());
        Android.Util.Log.Info(nameof(MobileApiDiscovery), $"mDNS found nothing yet, asking {addresses.Count} more addresses on the local network.");

        await AskAddressesAsync(searchId, addresses, "network scan");
    }

    private async Task AskAddressesAsync(int searchId, List<string> addresses, string route)
    {
        IEnumerable<Uri> query =
            from address in addresses
            select new Uri($"http://{address}:{ApiDiscovery.DefaultPort}");

        List<Uri> candidates = query.ToList();

        using SemaphoreSlim limit = new(ScanParallelism);
        await Task.WhenAll(candidates.Select(AskCandidateAsync));

        async Task AskCandidateAsync(Uri candidate)
        {
            await limit.WaitAsync();
            try
            {
                if (!_searchState.IsCurrent(searchId))
                    return;

                // A plain connect first: only an address with the port open gets the (much heavier) HTTP request.
                if (await IsPortOpenAsync(candidate) && await AnswersLikeApiAsync(candidate, ScanAnswerTimeout, logFailure: false))
                    await SetFoundAsync(searchId, AppIdentity.Name, candidate, route);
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
        AnswersLikeApiAsync(baseUri, ApiIdentityChecker.DefaultTimeout, logFailure: true);

    private async Task<bool> AnswersLikeApiAsync(Uri baseUri, TimeSpan timeout, bool logFailure)
    {
        ApiIdentityAnswer answer = await _identityChecker.AskAsync(baseUri, timeout);

        // Another device, nothing there, or a firewall in the way.
        if (answer != ApiIdentityAnswer.Api && logFailure)
            Android.Util.Log.Warn(nameof(MobileApiDiscovery), $"{baseUri} did not answer like the Api ({answer}).");

        return answer == ApiIdentityAnswer.Api;
    }

    // Only IPv4: an IPv6 address needs brackets in a URL, and a link-local one a scope.
    private static List<string> GetIPv4Addresses(NsdServiceInfo serviceInfo)
    {
        // Android 14 lists every address of the computer; before that there is only one.
        IEnumerable<Java.Net.InetAddress?> addresses = OperatingSystem.IsAndroidVersionAtLeast(34)
            ? serviceInfo.HostAddresses?.Cast<Java.Net.InetAddress?>() ?? []
            : [serviceInfo.Host];

        IEnumerable<string?> query =
            from address in addresses.OfType<Java.Net.Inet4Address>()
            select address.HostAddress;

        return query.OfType<string>().ToList();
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
                    await SetFoundAsync(searchId, serviceInfo.ServiceName ?? AppIdentity.Name, baseUri, "mDNS");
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
        private readonly MobileApiDiscovery _owner;
        private readonly int _searchId;

        /// <summary>
        /// The search that started this discovery.
        /// </summary>
        public int SearchId => _searchId;

        public DiscoveryListener(MobileApiDiscovery owner, int searchId)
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
            Android.Util.Log.Warn(nameof(MobileApiDiscovery), $"Starting discovery failed: {errorCode}");
        }

        public void OnStopDiscoveryFailed(string? serviceType, NsdFailure errorCode)
        {
        }
    }

    private sealed class ResolveListener : Java.Lang.Object, NsdManager.IResolveListener
    {
        private readonly MobileApiDiscovery _owner;
        private readonly int _searchId;

        public ResolveListener(MobileApiDiscovery owner, int searchId)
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
            Android.Util.Log.Warn(nameof(MobileApiDiscovery), $"Resolving {serviceInfo?.ServiceName} failed: {errorCode}");
            _owner.OnResolveFinished(_searchId);
        }
    }

    // Resolves a service on Android 34 and up.
    // Android may report the same service again when it changes; only the first answer counts, after which the callback is unregistered.
    [SupportedOSPlatform("android34.0")]
    private sealed class ServiceInfoCallback : Java.Lang.Object, NsdManager.IServiceInfoCallback
    {
        private readonly MobileApiDiscovery _owner;
        private readonly int _searchId;
        private readonly NsdManager _nsdManager;
        private bool _isFinished;

        public ServiceInfoCallback(MobileApiDiscovery owner, int searchId, NsdManager nsdManager)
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
            Android.Util.Log.Warn(nameof(MobileApiDiscovery), $"Resolving a service failed: {errorCode}");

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
