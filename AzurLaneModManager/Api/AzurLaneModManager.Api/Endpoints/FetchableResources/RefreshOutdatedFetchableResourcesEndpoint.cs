using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;

namespace AzurLaneModManager.Api.Endpoints.FetchableResources;

/// <summary>
/// Fetches every registered <see cref="IFetchableResource"/> that was not fetched a moment ago, and answers as <see cref="GetFetchableResourceVersionsEndpoint"/>
///  once the fetches have ended.
/// </summary>
public sealed class RefreshOutdatedFetchableResourcesEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(RefreshOutdatedFetchableResourcesRequest.Route, HandleAsync);

    // Only the wait ends when the app gives up: the fetch goes on until the Api stops, so a slow one is there for the next import instead of starting over.
    private static async Task<IResult> HandleAsync(FetchableResourceFetchService fetchService, FetchableResourceVersionsReader reader, IHostApplicationLifetime applicationLifetime, CancellationToken cancellationToken)
    {
        await fetchService.FetchOutdatedAsync(applicationLifetime.ApplicationStopping).WaitAsync(cancellationToken);

        return TypedResults.Ok(await reader.ReadAsync(cancellationToken));
    }
}
