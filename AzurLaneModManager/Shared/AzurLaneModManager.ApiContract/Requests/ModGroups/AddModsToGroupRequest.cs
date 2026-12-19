using System.Net.Http.Json;
using AzurLaneModManager.ApiContract.ModGroups;

namespace AzurLaneModManager.ApiContract.Requests.ModGroups;

/// <summary>
/// Add one or more mods to a group, all of them or none.
/// The Api answers 204 also when they already are in the group, and 404 when there is no such group or one of the mods does not exist.
/// When the group does not allow overlapping mods and mods change the same game files, it answers 409 with a <see cref="ModGroupAddConflict"/> and changes nothing,
///  unless the user agreed to every member that has to leave.
/// </summary>
public sealed class AddModsToGroupRequest : ApiRequest
{
    public const string Route = "/mod-groups/{groupId:guid}/mods";

    private readonly ModGroupAddition _addition;

    public Guid GroupId { get; }

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => $"/mod-groups/{GroupId}/mods";

    /// <summary>
    /// Adds the mods with <paramref name="modIds"/>; <paramref name="replacedModIds"/> are the members the user agreed to lose, from an earlier
    ///  <see cref="ModGroupAddConflict"/>.
    /// </summary>
    public AddModsToGroupRequest(Guid groupId, IReadOnlyList<Guid> modIds, IReadOnlyList<Guid>? replacedModIds = null)
    {
        GroupId = groupId;

        _addition = new ModGroupAddition { ModIds = modIds.ToList(), ReplacedModIds = (replacedModIds ?? []).ToList() };
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_addition, options: ApiJson.CreateOptions());
}
