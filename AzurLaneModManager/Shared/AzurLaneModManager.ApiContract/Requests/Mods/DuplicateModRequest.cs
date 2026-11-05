using System.Net.Http.Json;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// Copy a mod under another name (<see cref="ModDuplicate"/>): the Api copies its files and preview itself, so nothing is
/// uploaded again, and answers 201 with the new <see cref="Mod"/> (a new id, its first revision). 404 for an unknown mod,
/// 409 when a mod or draft has the name, 400 for no name.
/// </summary>
public sealed class DuplicateModRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/duplicate";

    private readonly ModDuplicate _duplicate;

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => $"/mods/{ModId}/duplicate";

    public DuplicateModRequest(Guid modId, ModDuplicate duplicate)
    {
        ModId = modId;
        _duplicate = duplicate;
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_duplicate, options: ApiJson.CreateOptions());
}
