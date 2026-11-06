namespace AzurLaneModManager.ApiContract.Requests.Versions;

/// <summary>
/// Asks the Api which build it is.
/// It answers with an <see cref="ApiVersion"/>, so an app can check that it was built from the same commit (<see cref="AppBuild.Commit"/>).
/// </summary>
public sealed class GetVersionRequest : ApiRequest
{
    public const string Route = "/version";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
