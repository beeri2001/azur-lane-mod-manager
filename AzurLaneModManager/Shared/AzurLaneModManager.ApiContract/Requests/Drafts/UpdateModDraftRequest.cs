using System.Net.Http.Json;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// Change the details of a draft that started already (<see cref="ModDraftStart"/>, as its start sent them), so a client can go on with it after the mod changed:
///  what arrived for a file still announced stays.
/// The Api answers 204; 400 when the details would not make a valid start; 404 when there is no such draft; 409 when the new name is taken, or the draft is
///  receiving a file or being committed.
/// </summary>
public sealed class UpdateModDraftRequest : ApiRequest
{
    public const string Route = StartModDraftRequest.Route;

    private readonly Guid _modId;
    private readonly ModDraftStart _start;

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{_modId}/draft";

    public UpdateModDraftRequest(Guid modId, ModDraftStart start)
    {
        _modId = modId;
        _start = start;
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_start, options: ApiJson.CreateOptions());
}
