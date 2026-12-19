using System.Net.Http.Json;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.ApiContract.Requests.Edits;

/// <summary>
/// Finish an edit: when every announced file (and the new preview, when it is replaced) has arrived, the Api applies the edit to the mod's files and its catalog
///  entry, raises its <see cref="AzurLaneModManager.Mods.Mod.Revision"/>, and answers 200 with the changed <see cref="AzurLaneModManager.Mods.Mod"/>. 409 with what
///  is missing, when the name was taken in the meantime, or when a file could not be changed (in use); the edit then stays open and the commit can be sent again.
/// 409 with a list of <see cref="ModGroupOverlap"/> named "groupOverlaps" when the mod would now change the same game files as other mods in a group that does not allow
///  that; the commit can be sent again with the overlaps the user agreed to, and those mods then leave the group.
/// </summary>
public sealed class CommitModEditRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/edit/commit";

    private readonly ModEditCommit _commit;

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => $"/mods/{ModId}/edit/commit";

    public CommitModEditRequest(Guid modId, IReadOnlyList<ModGroupOverlap>? agreedGroupOverlaps = null)
    {
        ModId = modId;

        _commit = new ModEditCommit { AgreedGroupOverlaps = (agreedGroupOverlaps ?? []).ToList() };
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_commit, options: ApiJson.CreateOptions());
}
