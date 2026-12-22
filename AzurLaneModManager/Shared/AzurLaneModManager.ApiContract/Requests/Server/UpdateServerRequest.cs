namespace AzurLaneModManager.ApiContract.Requests.Server;

/// <summary>
/// Asks the Api to update itself to the latest release, whose file for its system it has downloaded.
/// It answers 202 (Accepted) when it starts the update: the program it runs in unpacks its own part of the file and ends, and the new release's launcher (on Linux the
///  start script) swaps in the new version and starts it.
/// It answers 409 (Conflict) when the latest release is not newer or its file is not ready yet, and 501 (Not Implemented) when the program it runs in cannot update
///  itself (a build from the source code, or the Api on Linux when its start script did not start it).
/// With a 409 for a newer release, it starts downloading the file, so a later request can be accepted.
/// When the update cannot be started after the 202 (the unpacking failed), the Api keeps running as it was.
/// </summary>
public sealed class UpdateServerRequest : ApiRequest
{
    public const string Route = "/server/update";

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;
}
