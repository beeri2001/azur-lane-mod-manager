namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// Delete a mod: its stored files first, then its catalog entry. The Api answers 404 when there is no such mod, and 409 (the
/// mod stays in the catalog) when a file cannot be deleted, for example because a phone is downloading it.
/// </summary>
public sealed class DeleteModRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Delete;

    public override string Path => $"/mods/{ModId}";

    public DeleteModRequest(Guid modId)
    {
        ModId = modId;
    }
}
