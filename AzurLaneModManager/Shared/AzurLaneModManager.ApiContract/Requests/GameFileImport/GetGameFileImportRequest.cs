using AzurLaneModManager.ApiContract.GameFileImport;

namespace AzurLaneModManager.ApiContract.Requests.GameFileImport;

/// <summary>
/// The files of the pending import (<see cref="GameFileImportFile"/>), in no particular order; empty when the phone sent none, or the desktop app imported them all.
/// </summary>
public sealed class GetGameFileImportRequest : ApiRequest
{
    public const string Route = GameFileImportRoutes.Import;

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
