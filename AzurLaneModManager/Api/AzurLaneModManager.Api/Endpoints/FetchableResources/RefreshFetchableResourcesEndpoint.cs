using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;

namespace AzurLaneModManager.Api.Endpoints.FetchableResources;

/// <summary>
/// Fetches every registered <see cref="IFetchableResource"/> now, and answers as <see cref="GetFetchableResourceVersionsEndpoint"/> once the fetches have ended.
/// </summary>
public sealed class RefreshFetchableResourcesEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(RefreshFetchableResourcesRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(FetchableResourceFetchService fetchService, FetchableResourceVersionsReader reader, CancellationToken cancellationToken)
    {
        await fetchService.FetchAllAsync(cancellationToken);

        return TypedResults.Ok(await reader.ReadAsync(cancellationToken));
    }
}
