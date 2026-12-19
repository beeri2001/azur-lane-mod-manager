namespace AzurLaneModManager.ApiContract.Requests.ModGroups;

/// <summary>
/// Take a mod out of a group.
/// The Api answers 204 also when the mod is not in the group, and 404 when there is no such group.
/// </summary>
public sealed class RemoveModFromGroupRequest : ApiRequest
{
    public const string Route = "/mod-groups/{groupId:guid}/mods/{modId:guid}";

    public Guid GroupId { get; }

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Delete;

    public override string Path => $"/mod-groups/{GroupId}/mods/{ModId}";

    public RemoveModFromGroupRequest(Guid groupId, Guid modId)
    {
        GroupId = groupId;
        ModId = modId;
    }
}
