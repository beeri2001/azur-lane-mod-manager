namespace AzurLaneModManager.ApiContract.Requests.Server;

/// <summary>
/// Asks the Api to update itself to the latest release, whose zip it has downloaded.
/// It answers 202 (Accepted) when it starts the update: the program it runs in unpacks its own part of the zip, starts the new release's launcher and ends, and the
///  launcher swaps in the new version and starts it.
/// It answers 409 (Conflict) when the latest release is not newer or its zip is not ready yet, and 501 (Not Implemented) when the program it runs in cannot update
///  itself (the Api on its own, as on Linux, or a build from the source code).
/// With a 409 for a newer release, it starts downloading the zip, so a later request can be accepted.
/// When the update cannot be started after the 202 (the unpacking failed), the Api keeps running as it was.
/// </summary>
public sealed class UpdateServerRequest : ApiRequest
{
    public const string Route = "/server/update";

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;
}
