namespace AzurLaneModManager.ApiContract.Requests.GameFileImport;

/// <summary>
/// The bytes of one reference file of the pending import (<see cref="ApiContract.GameFileImport.GameFileImportFile.IsReference"/>); 404 when it is not there.
/// </summary>
public sealed class GetGameFileImportReferenceRequest : ApiRequest
{
    public const string Route = GameFileImportRoutes.Reference;

    /// <summary>
    /// The file's path relative to the game's files root.
    /// </summary>
    public string TargetPath { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"{GameFileImportRoutes.ReferencesPrefix}{string.Join('/', TargetPath.Split('/').Select(Uri.EscapeDataString))}";

    public GetGameFileImportReferenceRequest(string targetPath)
    {
        TargetPath = targetPath;
    }
}
