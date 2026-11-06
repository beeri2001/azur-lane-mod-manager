using System.Net.Http.Json;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// Start a draft of a mod with the id it will get, chosen by the client: sends its metadata (<see cref="ModDraftStart"/>).
/// The Api answers 201 when it opened the draft, and 200 when a draft with this id and name was opened already (an earlier start whose answer did not arrive); 409
///  when the id is another draft's or a mod's, or the name is taken.
/// </summary>
public sealed class StartModDraftRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/draft";

    private readonly Guid _modId;
    private readonly ModDraftStart _start;

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => $"/mods/{_modId}/draft";

    public StartModDraftRequest(Guid modId, ModDraftStart start)
    {
        _modId = modId;
        _start = start;
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_start, options: ApiJson.CreateOptions());
}
