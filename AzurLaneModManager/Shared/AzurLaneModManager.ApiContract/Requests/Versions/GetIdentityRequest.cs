namespace AzurLaneModManager.ApiContract.Requests.Versions;

/// <summary>
/// Asks the Api who it is. It answers with <see cref="AppIdentity.Name"/>, so an app can check that an address really
/// is the Api.
/// </summary>
public sealed class GetIdentityRequest : ApiRequest
{
    public const string Route = "/";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
