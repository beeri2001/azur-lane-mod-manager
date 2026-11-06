using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Endpoints.FetchableResources;

/// <summary>
/// The version every registered <see cref="IFetchableResource"/> holds, by its file name.
/// </summary>
public sealed class GetFetchableResourceVersionsEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetFetchableResourceVersionsRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(IEnumerable<IFetchableResource> resources, CancellationToken cancellationToken)
    {
        Dictionary<string, string> versions = [];
        foreach (IFetchableResource resource in resources)
            versions[resource.FileName] = await resource.GetVersionAsync(cancellationToken);

        return TypedResults.Ok(new FetchableResourceVersions { Versions = versions });
    }
}
