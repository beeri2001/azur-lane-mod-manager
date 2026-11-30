using AzurLaneModManager.ApiSearch;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Updates;

public static class UpdatesServiceCollectionExtensions
{
    /// <summary>
    /// Register the <see cref="UpdateCheckService"/>, with its client.
    /// </summary>
    public static IServiceCollection AddUpdateCheck(this IServiceCollection services)
    {
        services.AddLocalNetworkHttpClient(UpdateCheckService.HttpClientName, UpdateCheckService.RequestTimeout);
        services.AddSingleton<UpdateCheckService>();

        return services;
    }
}
