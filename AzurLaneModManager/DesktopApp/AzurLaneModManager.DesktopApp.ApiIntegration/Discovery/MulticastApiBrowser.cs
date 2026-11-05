using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using AzurLaneModManager.ApiContract.Discovery;
using Makaretu.Dns;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

/// <summary>
/// Finds the Apis that advertise themselves with mDNS/DNS-SD (as <see cref="ApiDiscovery.ServiceType"/>), the way the
/// phone finds them.
/// </summary>
public sealed class MulticastApiBrowser : IApiNetworkBrowser
{
    private static readonly DomainName ServiceDomain = new DomainName($"{ApiDiscovery.ServiceType}.local");

    /// <summary>
    /// Listen for the Apis that advertise themselves for <paramref name="duration"/>; finds nothing when mDNS cannot be
    /// used here (no network, or its port is taken).
    /// </summary>
    public async Task<IReadOnlyList<Uri>> BrowseAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        Lock foundLock = new Lock();
        List<Uri> found = [];

        try
        {
            using ServiceDiscovery serviceDiscovery = new ServiceDiscovery();
            serviceDiscovery.ServiceInstanceDiscovered += OnServiceInstanceDiscovered;
            try
            {
                serviceDiscovery.QueryServiceInstances(ApiDiscovery.ServiceType);
                await Task.Delay(duration, cancellationToken);
            }
            finally
            {
                serviceDiscovery.ServiceInstanceDiscovered -= OnServiceInstanceDiscovered;
            }
        }
        catch (Exception exception) when (exception is SocketException or NetworkInformationException)
        {
            // mDNS is a convenience: the search goes on without it.
        }

        lock (foundLock)
            return found.ToList();

        // The answer carries the instance's port (its SRV record) and the computer's addresses (its A records). The
        // computers on the network also answer for their other services (printers, media players): only the Api's count.
        void OnServiceInstanceDiscovered(object? sender, ServiceInstanceDiscoveryEventArgs eventArgs)
        {
            List<ResourceRecord> records = [.. eventArgs.Message.Answers, .. eventArgs.Message.AdditionalRecords];

            IEnumerable<SRVRecord> serviceQuery =
                from service in records.OfType<SRVRecord>()
                where service.Name.IsSubdomainOf(ServiceDomain)
                select service;

            IEnumerable<ARecord> addressQuery =
                from addressRecord in records.OfType<ARecord>()
                where addressRecord.Address.AddressFamily == AddressFamily.InterNetwork
                select addressRecord;

            List<SRVRecord> services = serviceQuery.ToList();
            List<ARecord> addressRecords = addressQuery.ToList();

            foreach (SRVRecord service in services)
            {
                foreach (IPAddress address in GetAddresses(service, addressRecords))
                {
                    Uri baseUri = new UriBuilder(Uri.UriSchemeHttp, address.ToString(), service.Port).Uri;

                    lock (foundLock)
                    {
                        if (!found.Contains(baseUri))
                            found.Add(baseUri);
                    }
                }
            }
        }
    }

    // Only IPv4 (an IPv6 address needs brackets in a URL, and a link-local one a scope): the addresses of the service's
    // own computer when the answer names them, otherwise every address in it.
    private static List<IPAddress> GetAddresses(SRVRecord service, List<ARecord> addressRecords)
    {
        IEnumerable<IPAddress> ownQuery =
            from addressRecord in addressRecords
            where addressRecord.Name == service.Target
            select addressRecord.Address;

        List<IPAddress> ownAddresses = ownQuery.ToList();
        if (ownAddresses.Count > 0)
            return ownAddresses;

        IEnumerable<IPAddress> anyQuery =
            from addressRecord in addressRecords
            select addressRecord.Address;

        return anyQuery.ToList();
    }
}
