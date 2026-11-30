using AzurLaneModManager.ApiSearch;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.FetchableResources;

public static class FetchableResourceVersionServiceCollectionExtensions
{
    /// <summary>
    /// Register the <see cref="FetchableResourceVersionService"/>, with its client.
    /// </summary>
    public static IServiceCollection AddFetchableResourceVersions(this IServiceCollection services)
    {
        services.AddLocalNetworkHttpClient(FetchableResourceVersionService.HttpClientName, FetchableResourceVersionService.RequestTimeout);
        services.AddSingleton<FetchableResourceVersionService>();

        return services;
    }
}
