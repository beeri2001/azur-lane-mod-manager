using System.Net.Http.Json;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.ApiContract.Requests.Edits;

/// <summary>
/// Start editing a mod: sends the mod as it should be afterwards (<see cref="ModEditStart"/>). The Api answers 201, 404 for
/// an unknown mod, 409 when the mod is already being edited or another mod (or draft) has the name, and 400 for anything
/// else it cannot accept. The mod stays as it is until the edit is committed.
/// </summary>
public sealed class StartModEditRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/edit";

    private readonly ModEditStart _start;

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => $"/mods/{ModId}/edit";

    public StartModEditRequest(Guid modId, ModEditStart start)
    {
        ModId = modId;
        _start = start;
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_start, options: ApiJson.CreateOptions());
}
