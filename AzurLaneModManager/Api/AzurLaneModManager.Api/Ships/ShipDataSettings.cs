using AzurLaneModManager.Api.Updates;

namespace AzurLaneModManager.Api.Ships;

/// <summary>
/// Where the Api fetches the ship data from, and how often. The "ShipData" section of the configuration can set "Address"
/// (an http or https address of a ship data file; default: the file in the suite repository's FetchableResources directory
/// at its "fetchable-resources" tag, which is moved along whenever a fetchable resource changes) and "RefreshInterval"
/// (default six hours).
/// </summary>
public sealed class ShipDataSettings
{
    private const string SectionName = "ShipData";
    private const string AddressKey = "Address";
    private const string RefreshIntervalKey = "RefreshInterval";
    private const string DefaultAddress = $"https://raw.githubusercontent.com/{UpdateSettings.DefaultRepository}/fetchable-resources/FetchableResources/ships.json";
    private static readonly TimeSpan DefaultRefreshInterval = TimeSpan.FromHours(6);

    public Uri Address { get; }

    /// <summary>
    /// How long the Api waits after one fetch before the next.
    /// </summary>
    public TimeSpan RefreshInterval { get; }

    public ShipDataSettings(Uri address, TimeSpan refreshInterval)
    {
        Address = address;
        RefreshInterval = refreshInterval;
    }

    /// <summary>
    /// Reads the settings from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <exception cref="InvalidOperationException">
        /// The address is not an http or https address, or the interval is not a positive time span.
        /// </exception>
        public static ShipDataSettings FromConfiguration(IConfiguration configuration)
        {
            IConfigurationSection section = configuration.GetSection(SectionName);
            string address = section.GetValue(AddressKey, DefaultAddress) ?? DefaultAddress;
            TimeSpan refreshInterval = section.GetValue(RefreshIntervalKey, DefaultRefreshInterval);

            if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                throw new InvalidOperationException($"The ship data address '{address}' (setting '{SectionName}:{AddressKey}') is not an http or https address.");
            if (refreshInterval <= TimeSpan.Zero)
                throw new InvalidOperationException($"The ship data refresh interval {refreshInterval} (setting '{SectionName}:{RefreshIntervalKey}') must be longer than zero.");

            return new ShipDataSettings(uri, refreshInterval);
        }
    }
}
