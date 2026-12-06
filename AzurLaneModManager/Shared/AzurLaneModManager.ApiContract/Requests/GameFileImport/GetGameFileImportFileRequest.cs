namespace AzurLaneModManager.ApiContract.Requests.GameFileImport;

/// <summary>
/// The bytes of one file of the pending import; 404 when it is not there.
/// </summary>
public sealed class GetGameFileImportFileRequest : ApiRequest
{
    public const string Route = GameFileImportRoutes.File;

    /// <summary>
    /// The file's path relative to the game's files root.
    /// </summary>
    public string TargetPath { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"{GameFileImportRoutes.FilesPrefix}{string.Join('/', TargetPath.Split('/').Select(Uri.EscapeDataString))}";

    public GetGameFileImportFileRequest(string targetPath)
    {
        TargetPath = targetPath;
    }
}
