using AzurLaneModManager.Api.Server;
using AzurLaneModManager.ApiContract.Requests.Server;

namespace AzurLaneModManager.Api.Endpoints.Server;

/// <summary>
/// Asks the program the server runs in to stop it and start a new one (<see cref="RestartServerRequest"/>).
/// </summary>
public sealed class RestartServerEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(RestartServerRequest.Route, Handle);

    private static IResult Handle(ServerEndingService endings)
    {
        endings.Request(ServerEnding.Restart);

        return TypedResults.StatusCode(StatusCodes.Status202Accepted);
    }
}
