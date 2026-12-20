namespace AzurLaneModManager.ApiContract.Requests.ModGroups;

/// <summary>
/// Every mod group with its members.
/// </summary>
public sealed class GetModGroupsRequest : ApiRequest
{
    public const string Route = "/mod-groups";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
