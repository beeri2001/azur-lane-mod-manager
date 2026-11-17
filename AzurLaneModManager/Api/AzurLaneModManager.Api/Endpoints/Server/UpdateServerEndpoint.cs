using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Requests.Server;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Endpoints.Server;

/// <summary>
/// Asks the program the server runs in to update it from the newer release's zip (<see cref="UpdateServerRequest"/>).
/// </summary>
public sealed class UpdateServerEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(UpdateServerRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ServerHost host, LatestVersionService latestVersionService, ReleaseFileService releaseFileService, ServerUpdateService updates, CancellationToken cancellationToken)
    {
        if (!host.CanUpdateItself)
            return TypedResults.StatusCode(StatusCodes.Status501NotImplemented);

        // The latest version also offers the release's files, so the zip is known after a restart too.
        LatestVersion latestVersion = await latestVersionService.GetAsync(askedCommit: null, cancellationToken);
        if (latestVersion.ApiBuild != BuildFreshness.Outdated)
            return TypedResults.Conflict();

        ReadyReleaseFile? zip = releaseFileService.FindReadyFile(ReleaseFileKinds.DesktopAndApiWindowsX64);
        if (zip is null)
            return TypedResults.Conflict();

        updates.Request(zip);

        return TypedResults.StatusCode(StatusCodes.Status202Accepted);
    }
}
