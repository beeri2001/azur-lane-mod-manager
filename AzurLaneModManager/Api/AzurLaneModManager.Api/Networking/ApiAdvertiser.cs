using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Makaretu.Dns;

namespace AzurLaneModManager.Api.Networking;

/// <summary>
/// Advertises the Api on the local network with mDNS/DNS-SD for as long as it runs, so the apps find it by themselves.
/// </summary>
public sealed class ApiAdvertiser : IHostedService
{
    private readonly ApiNetworkSettings _settings;
    private readonly ILogger<ApiAdvertiser> _logger;
    private ServiceDiscovery? _serviceDiscovery;
    private ServiceProfile? _serviceProfile;

    public ApiAdvertiser(ApiNetworkSettings settings, ILogger<ApiAdvertiser> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // The machine name tells apart two Apis on one network.
        string instanceName = $"{AppIdentity.Name} ({Environment.MachineName})";

        try
        {
            _serviceProfile = new ServiceProfile(instanceName, ApiDiscovery.ServiceType, (ushort)_settings.Port, GetLanAddresses());
            _serviceDiscovery = new ServiceDiscovery();
            _serviceDiscovery.Advertise(_serviceProfile);
            _serviceDiscovery.Announce(_serviceProfile);

            _logger.LogInformation("Advertising '{InstanceName}' on the local network (mDNS {ServiceType}, port {Port}).", instanceName, ApiDiscovery.ServiceType, _settings.Port);
        }
        catch (Exception exception)
        {
            // Discovery is a convenience: without it the Api still works and an address can be typed in.
            _logger.LogWarning(exception, "Could not advertise the Api on the local network, so the apps will not find it by themselves.");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (_serviceDiscovery is not null && _serviceProfile is not null)
        {
            // Tells the network the Api is gone, instead of leaving it listed until the advertisement expires.
            _serviceDiscovery.Unadvertise(_serviceProfile);
            _serviceDiscovery.Dispose();
        }

        return Task.CompletedTask;
    }

    // The addresses of the networks that lead somewhere (have a gateway): advertising every adapter's address would also list the virtual ones of Hyper-V, WSL, Docker
    //  or a VPN, which a phone cannot reach.
    // Null (all addresses) when no network has a gateway.
    private static IReadOnlyList<IPAddress>? GetLanAddresses()
    {
        IEnumerable<IPAddress> query =
            from networkInterface in NetworkInterface.GetAllNetworkInterfaces()
            where networkInterface.OperationalStatus == OperationalStatus.Up
            where networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback
            let properties = networkInterface.GetIPProperties()
            where properties.GatewayAddresses.Any(gateway => gateway.Address.AddressFamily == AddressFamily.InterNetwork
                && !gateway.Address.Equals(IPAddress.Any))
            from unicastAddress in properties.UnicastAddresses
            where unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork
            select unicastAddress.Address;

        List<IPAddress> addresses = query.ToList();

        return addresses.Count > 0 ? addresses : null;
    }
}
