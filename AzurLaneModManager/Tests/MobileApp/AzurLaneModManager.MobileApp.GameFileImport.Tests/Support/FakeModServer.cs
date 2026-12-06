using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.LibraryStorage;

namespace AzurLaneModManager.MobileApp.GameFileImport.Tests.Support;

/// <summary>
/// A mod server in memory, as far as sending game files goes: it tells its free space and stores the files it is sent.
/// A test can make it answer with another hash, refuse a file, or drop the connection at a file.
/// </summary>
internal sealed class FakeModServer : HttpMessageHandler
{
    public static readonly Uri BaseUri = new Uri("http://mod-server.test/");

    private readonly Lock _lock = new();
    private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
    private readonly HashSet<string> _refusedPaths = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _corruptedPaths = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _droppedPaths = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// The free space the server reports; null for a disk that cannot tell.
    /// </summary>
    public long? FreeBytes { get; set; } = 100L * 1024 * 1024 * 1024;

    /// <summary>
    /// Called with each file's target path as it arrives, before it is answered.
    /// </summary>
    public Action<string>? FileArriving { get; set; }

    public IReadOnlyDictionary<string, byte[]> Files
    {
        get
        {
            lock (_lock)
                return new Dictionary<string, byte[]>(_files);
        }
    }

    public void Refuse(string targetPath)
    {
        lock (_lock)
            _refusedPaths.Add(targetPath);
    }

    public void AnswerWithOtherHash(string targetPath)
    {
        lock (_lock)
            _corruptedPaths.Add(targetPath);
    }

    public void DropConnectionAt(string targetPath)
    {
        lock (_lock)
            _droppedPaths.Add(targetPath);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath);

        if (request.Method == HttpMethod.Get && path == GetDiskSpaceRequest.Route)
            return JsonAnswer(new DiskSpaceInfo { FreeBytes = FreeBytes, TotalBytes = FreeBytes });

        if (request.Method == HttpMethod.Put && path.StartsWith(GameFileImportRoutes.FilesPrefix, StringComparison.Ordinal))
            return await ReceiveFileAsync(path[GameFileImportRoutes.FilesPrefix.Length..], request.Content!, cancellationToken);

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private async Task<HttpResponseMessage> ReceiveFileAsync(string targetPath, HttpContent content, CancellationToken cancellationToken)
    {
        byte[] bytes = await content.ReadAsByteArrayAsync(cancellationToken);
        FileArriving?.Invoke(targetPath);

        lock (_lock)
        {
            if (_droppedPaths.Contains(targetPath))
                throw new HttpRequestException("The test dropped the connection.");

            if (_refusedPaths.Contains(targetPath))
                return new HttpResponseMessage(HttpStatusCode.BadRequest);

            _files[targetPath] = bytes;
            string hash = _corruptedPaths.Contains(targetPath) ? new string('0', 64) : Convert.ToHexStringLower(SHA256.HashData(bytes));

            return JsonAnswer(new GameFileImportReceipt { TargetPath = targetPath, Length = bytes.Length, ContentHash = hash });
        }
    }

    private static HttpResponseMessage JsonAnswer<T>(T value) =>
        new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(value, options: ApiJson.CreateOptions()) };
}
