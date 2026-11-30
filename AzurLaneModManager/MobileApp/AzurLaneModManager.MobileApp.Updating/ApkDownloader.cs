using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;

namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// Downloads the release's APK from the mod server into a file, and checks it against the size and the digest the mod server listed.
/// A file that already holds a part of the APK is continued: changing "Install unknown apps" in Android's settings can stop the app on some Android versions.
/// </summary>
public sealed class ApkDownloader
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the APK is downloaded from the mod server with.
    /// </summary>
    public const string HttpClientName = nameof(ApkDownloader);

    private const int BufferSize = 81920;
    private const int WholeFilePercentage = 100;
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromMinutes(1);

    private readonly IHttpClientFactory _httpClientFactory;

    public ApkDownloader(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Writes the APK <paramref name="listedFile"/> describes into <paramref name="apkPath"/>, reporting each whole percentage received to <paramref name="progress"/>.
    /// Reading stops past the listed size, so a mod server that sends more cannot fill the device.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="IOException">Reading or writing <paramref name="apkPath"/> failed.</exception>
    /// <exception cref="UnauthorizedAccessException"><paramref name="apkPath"/> cannot be written.</exception>
    public async Task<ApkDownloadResult> DownloadAsync(DiscoveredApi api, ReleaseFileStatus listedFile, string apkPath, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        long existingLength = await ReadUsablePartLengthAsync(listedFile, apkPath, cancellationToken);
        if (existingLength == listedFile.Size)
        {
            progress?.Report(WholeFilePercentage);
            return ApkDownloadResult.Downloaded;
        }

        try
        {
            using HttpRequestMessage request = CreateRequest(api, listedFile, existingLength);
            using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            return await ReadAnswerAsync(response, listedFile, apkPath, existingLength, progress, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return ApkDownloadResult.ModServerFailed;
        }
    }

    // The length of the part to continue: a whole file that is not the listed one, or a longer one, starts over.
    private static async Task<long> ReadUsablePartLengthAsync(ReleaseFileStatus listedFile, string apkPath, CancellationToken cancellationToken)
    {
        FileInfo file = new FileInfo(apkPath);
        if (!file.Exists)
            return 0;

        if (file.Length < listedFile.Size)
            return file.Length;

        if (file.Length == listedFile.Size && await HasDigestAsync(apkPath, listedFile.Sha256, cancellationToken))
            return file.Length;

        file.Delete();

        return 0;
    }

    private static async Task<bool> HasDigestAsync(string path, string sha256, CancellationToken cancellationToken)
    {
        await using FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);
        byte[] digest = await SHA256.HashDataAsync(file, cancellationToken);

        return Convert.ToHexStringLower(digest) == sha256;
    }

    private static HttpRequestMessage CreateRequest(DiscoveredApi api, ReleaseFileStatus listedFile, long existingLength)
    {
        HttpRequestMessage request = new GetReleaseFileRequest(ReleaseFileKinds.AndroidArm64AndX64).ToHttpRequest(api.BaseUri);
        if (existingLength > 0)
        {
            request.Headers.Range = new RangeHeaderValue(existingLength, null);
            request.Headers.IfRange = new RangeConditionHeaderValue(new EntityTagHeaderValue($"\"{listedFile.Sha256}\""));
        }

        return request;
    }

    private static async Task<ApkDownloadResult> ReadAnswerAsync(
        HttpResponseMessage response,
        ReleaseFileStatus listedFile,
        string apkPath,
        long existingLength,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
            return ApkDownloadResult.NotOffered;

        if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
            return ApkDownloadResult.NotReady;

        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
            return Refuse(apkPath);

        if (!response.IsSuccessStatusCode)
            return ApkDownloadResult.ModServerFailed;

        // Any answer but a part from where the file stopped replaces what is there.
        bool continues = response.StatusCode == HttpStatusCode.PartialContent;
        if (continues && response.Content.Headers.ContentRange?.From != existingLength)
            return Refuse(apkPath);

        long startLength = continues ? existingLength : 0;
        long? announcedLength = response.Content.Headers.ContentLength;
        if (announcedLength is long length && startLength + length != listedFile.Size)
            return Refuse(apkPath);

        return await WriteAsync(response, listedFile, apkPath, startLength, progress, cancellationToken);
    }

    private static async Task<ApkDownloadResult> WriteAsync(
        HttpResponseMessage response,
        ReleaseFileStatus listedFile,
        string apkPath,
        long startLength,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        long received = startLength;
        bool isWithinSize = true;
        using (CancellationTokenSource readCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using FileStream target = new FileStream(apkPath, startLength > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);

            byte[] buffer = new byte[BufferSize];
            int reportedPercentage = -1;
            int readCount;
            readCancellation.CancelAfter(ReadTimeout);
            while ((readCount = await ReadAsync(source, buffer, readCancellation.Token)) > 0)
            {
                readCancellation.CancelAfter(ReadTimeout);
                received += readCount;
                if (received > listedFile.Size)
                {
                    isWithinSize = false;
                    break;
                }

                await target.WriteAsync(buffer.AsMemory(0, readCount), cancellationToken);

                int percentage = (int)(received * WholeFilePercentage / listedFile.Size);
                if (percentage != reportedPercentage)
                {
                    reportedPercentage = percentage;
                    progress?.Report(percentage);
                }
            }
        }

        if (!isWithinSize)
            return Refuse(apkPath);

        if (received < listedFile.Size)
            return ApkDownloadResult.ModServerFailed;

        return await HasDigestAsync(apkPath, listedFile.Sha256, cancellationToken) ? ApkDownloadResult.Downloaded : Refuse(apkPath);
    }

    private static ApkDownloadResult Refuse(string apkPath)
    {
        File.Delete(apkPath);

        return ApkDownloadResult.NotTheListedFile;
    }

    // An answer that is cut off is the mod server's failure, which an IOException from writing the file is not.
    private static async Task<int> ReadAsync(Stream source, byte[] buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await source.ReadAsync(buffer, cancellationToken);
        }
        catch (IOException exception)
        {
            throw new HttpRequestException("The mod server stopped sending the APK.", exception);
        }
    }
}
