using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Events;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.ApiSearch;

public static class ApiSearchServiceCollectionExtensions
{
    /// <summary>
    /// Register the <see cref="ApiIdentityChecker"/> and the <see cref="ApiBuildChecker"/>, with their clients.
    /// </summary>
    public static IServiceCollection AddApiChecks(this IServiceCollection services)
    {
        services.AddLocalNetworkHttpClient(ApiIdentityChecker.HttpClientName, Timeout.InfiniteTimeSpan);
        services.AddLocalNetworkHttpClient(ApiBuildChecker.HttpClientName, Timeout.InfiniteTimeSpan);
        services.AddSingleton<ApiIdentityChecker>();
        services.AddSingleton<ApiBuildChecker>();

        return services;
    }

    /// <summary>
    /// Register the <see cref="HttpClient"/> named <paramref name="name"/> for the mod server on this device or the local network, ending a request after
    ///  <paramref name="timeout"/>.
    /// It goes around the system's proxy: a proxy would see (or block) the addresses of the user's own devices.
    /// It sends with .NET's own handler, also on Android, so a request that cannot connect says so (<see cref="HttpRequestError"/>); Android's own handler reports it as an
    ///  exception without that detail.
    /// </summary>
    public static IHttpClientBuilder AddLocalNetworkHttpClient(this IServiceCollection services, string name, TimeSpan timeout) =>
        services.AddHttpClient(name, client => client.Timeout = timeout)
            .ConfigurePrimaryHttpMessageHandler(CreateHandlerWithoutProxy);

    /// <summary>
    /// Register the <see cref="HttpClient"/> named <paramref name="name"/> as <see cref="AddLocalNetworkHttpClient"/> does, for the requests to the mod server that was
    ///  found: a request that cannot connect to it loses it, so the app searches again (<see cref="ApiConnectionLossHandler"/>).
    /// </summary>
    public static IHttpClientBuilder AddFoundApiHttpClient(this IServiceCollection services, string name, TimeSpan timeout) =>
        services.AddLocalNetworkHttpClient(name, timeout)
            .AddHttpMessageHandler(CreateConnectionLossHandler);

    private static HttpMessageHandler CreateHandlerWithoutProxy() =>
        new SocketsHttpHandler { UseProxy = false };

    private static DelegatingHandler CreateConnectionLossHandler(IServiceProvider services) =>
        new ApiConnectionLossHandler(services.GetRequiredService<ApiSearchState>(), services.GetRequiredService<IEventBus>());
}
