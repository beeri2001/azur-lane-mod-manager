namespace AzurLaneModManager.ApiContract.Requests.ModGroups;

/// <summary>
/// Add a mod to a group.
/// The Api answers 204 also when the mod already is in the group, and 404 when there is no such group or mod.
/// </summary>
public sealed class AddModToGroupRequest : ApiRequest
{
    public const string Route = "/mod-groups/{groupId:guid}/mods/{modId:guid}";

    public Guid GroupId { get; }

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mod-groups/{GroupId}/mods/{ModId}";

    public AddModToGroupRequest(Guid groupId, Guid modId)
    {
        GroupId = groupId;
        ModId = modId;
    }
}
