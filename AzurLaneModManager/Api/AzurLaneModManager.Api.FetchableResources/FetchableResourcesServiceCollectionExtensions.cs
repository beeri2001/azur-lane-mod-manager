using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AzurLaneModManager.Api.FetchableResources;

public static class FetchableResourcesServiceCollectionExtensions
{
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Register the fetching of the fetchable resources, with its settings from <paramref name="configuration"/> (see <see cref="FetchableResourceSettings"/>).
    /// The resources themselves are registered as
    /// <see cref="IFetchableResource"/> services by their features.
    /// </summary>
    /// <exception cref="InvalidOperationException">A setting is not valid.</exception>
    public static IServiceCollection AddFetchableResources(this IServiceCollection services, IConfiguration configuration)
    {
        FetchableResourceSettings settings = FetchableResourceSettings.Factory.FromConfiguration(configuration);

        services.AddSingleton(settings);
        services.AddSingleton(new GitHubFetchableResourceClient(new HttpClient { Timeout = DownloadTimeout }, settings));
        services.AddSingleton<TooNewResourceService>();
        services.AddSingleton<FetchableResourceFetchService>();
        services.AddSingleton<FetchableResourceVersionsReader>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<FetchableResourceRefresher>();

        return services;
    }
}
