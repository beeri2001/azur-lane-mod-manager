using AzurLaneModManager.ApiContract;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// Where the fetchable resources are, and how often they are fetched. The "FetchableResources" section of the
/// configuration can set "BaseAddress" (an http or https address of the directory holding the files; default: the suite
/// repository's FetchableResources directory at its "fetchable-resources" tag, which is moved along whenever a file there
/// changes) and "RefreshInterval" (default six hours).
/// </summary>
public sealed class FetchableResourceSettings
{
    private const string SectionName = "FetchableResources";
    private const string BaseAddressKey = "BaseAddress";
    private const string RefreshIntervalKey = "RefreshInterval";
    private const string DefaultBaseAddress = $"https://raw.githubusercontent.com/{AppIdentity.Repository}/fetchable-resources/FetchableResources/";
    private static readonly TimeSpan DefaultRefreshInterval = TimeSpan.FromHours(6);

    /// <summary>
    /// The directory holding the files, ending with a slash, so a file's name can follow it.
    /// </summary>
    public Uri BaseAddress { get; }

    /// <summary>
    /// How long the Api waits after fetching the resources before it fetches them again.
    /// </summary>
    public TimeSpan RefreshInterval { get; }

    public FetchableResourceSettings(Uri baseAddress, TimeSpan refreshInterval)
    {
        BaseAddress = baseAddress;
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
        public static FetchableResourceSettings FromConfiguration(IConfiguration configuration)
        {
            IConfigurationSection section = configuration.GetSection(SectionName);
            string address = section.GetValue(BaseAddressKey, DefaultBaseAddress) ?? DefaultBaseAddress;
            TimeSpan refreshInterval = section.GetValue(RefreshIntervalKey, DefaultRefreshInterval);

            if (!address.EndsWith('/'))
                address += "/";
            if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? baseAddress) || (baseAddress.Scheme != Uri.UriSchemeHttps && baseAddress.Scheme != Uri.UriSchemeHttp))
                throw new InvalidOperationException($"The fetchable resources' address '{address}' (setting '{SectionName}:{BaseAddressKey}') is not an http or https address.");
            if (refreshInterval <= TimeSpan.Zero)
                throw new InvalidOperationException($"The fetchable resources' refresh interval {refreshInterval} (setting '{SectionName}:{RefreshIntervalKey}') must be longer than zero.");

            return new FetchableResourceSettings(baseAddress, refreshInterval);
        }
    }
}
