namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// The read side of the catalog, used by the phone and the desktop app. Each endpoint is a class of its own; this is the one
/// place that lists them and maps them, by hand for now.
/// </summary>
public static class ModEndpoints
{
    public static void MapModEndpoints(this WebApplication app)
    {
        ApiEndpoint[] endpoints =
        [
            new GetModsEndpoint(),
            new GetModEndpoint(),
            new GetModFileEndpoint(),
            new GetModPreviewEndpoint(),
            new GetStaleDirectoriesEndpoint(),
            new DeleteStaleDirectoriesEndpoint()
        ];

        foreach (ApiEndpoint endpoint in endpoints)
            endpoint.Map(app);
    }
}
