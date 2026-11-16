using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;

namespace AzurLaneModManager.Api.Endpoints.FetchableResources;

/// <summary>
/// The version every registered <see cref="IFetchableResource"/> holds, by its file name, and how its last fetch ended.
/// </summary>
public sealed class GetFetchableResourceVersionsEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetFetchableResourceVersionsRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(FetchableResourceVersionsReader reader, CancellationToken cancellationToken) =>
        TypedResults.Ok(await reader.ReadAsync(cancellationToken));
}
