using System.Net.Http.Json;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.ApiContract.Requests;

/// <summary>
/// Start a draft of a mod: sends its metadata (<see cref="ModDraftStart"/>) and gets the id the mod will get (a plain GUID as JSON).
/// The Api answers 409 when a mod with that name already exists or is being drafted.
/// </summary>
public sealed class StartModDraftRequest : ApiRequest
{
    public const string Route = "/mods/drafts";

    private readonly ModDraftStart _start;

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;

    public StartModDraftRequest(ModDraftStart start)
    {
        _start = start;
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_start, options: ApiJson.CreateOptions());
}
