using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// Asks GitHub's REST API about the suite's repository: its latest release (with the commit its tag points at and the files its file list names), and how a build's
///  commit compares with it.
/// Without a token, so it only sees a public repository, and GitHub allows 60 questions an hour from one address; <see cref="LatestVersionService"/> keeps the answers.
/// </summary>
public sealed class GitHubReleaseClient
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> GitHub is asked with.
    /// </summary>
    public const string HttpClientName = nameof(GitHubReleaseClient);

    /// <summary>
    /// How long GitHub gets to answer a question, and to send the whole file list.
    /// </summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private const string UserAgent = "AzurLaneModManager";
    private const string GitHubMediaType = "application/vnd.github+json";
    private const string Sha256DigestPrefix = "sha256:";
    private const int Sha256DigestLength = 64;
    private static readonly Uri GitHubApiUri = new Uri("https://api.github.com/");

    // The release's list of its files, and the one format of it this version reads.
    // Its name and its format stay the same in every version: a later version only adds properties, which an older mod server ignores.
    // A change an older mod server cannot read goes into another file next to it, and the release keeps this one, or the older mod servers stop finding updates.
    private const string FileListName = "release-files.json";
    private const int FileListFormat = 1;
    private const long LargestFileListSize = 64 * 1024;
    private static readonly byte[] Utf8ByteOrderMark = [0xEF, 0xBB, 0xBF];

    // Those of every system, whichever this one is: the desktop app gets the Windows zip from a mod server on Linux too.
    private static readonly HashSet<string> KnownKinds =
    [
        ReleaseFileKinds.DesktopAndApiWindowsX64,
        ReleaseFileKinds.ApiLinuxArm64,
        ReleaseFileKinds.ApiLinuxX64,
        ReleaseFileKinds.AndroidArm64AndX64
    ];

    private static readonly IReadOnlyDictionary<string, BuildFreshness> FreshnessByCompareStatus = new Dictionary<string, BuildFreshness>
    {
        // GitHub compares base (the build) with head (the release): "ahead" means the release has commits the build has not.
        ["ahead"] = BuildFreshness.Outdated,
        ["identical"] = BuildFreshness.UpToDate,
        ["behind"] = BuildFreshness.UpToDate,
        ["diverged"] = BuildFreshness.Unknown
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly Uri _gitHubApiUri;
    private readonly bool _allowsHttp;

    /// <param name="httpClientFactory">Creates the client to ask GitHub with (<see cref="HttpClientName"/>).</param>
    /// <param name="gitHubApiAddress">An address that answers in place of GitHub's REST API, or null for GitHub's own.</param>
    /// <param name="allowsHttp">Whether files may be offered over http too, for a fake GitHub in a debug build; never for GitHub itself.</param>
    public GitHubReleaseClient(IHttpClientFactory httpClientFactory, Uri? gitHubApiAddress = null, bool allowsHttp = false)
    {
        _httpClientFactory = httpClientFactory;
        _allowsHttp = allowsHttp;

        _gitHubApiUri = gitHubApiAddress ?? GitHubApiUri;
    }

    /// <summary>
    /// The latest release of <paramref name="repository"/> ("owner/name"), as GitHub decides it; with <see cref="ReleaseLookup.NoRelease"/> when the repository has
    ///  none, or <see cref="ReleaseLookup.Unreachable"/> when GitHub does not show it (it is private, or does not exist) or does not have the release's tag.
    /// The release offers the files its file list ("release-files.json", one of its files) names for a kind this version knows (<see cref="ReleaseFileKinds"/>), when
    ///  the list is of this release's commit and each file is in the release with the size and the SHA-256 digest the list gives.
    /// A release without a usable list is found, with no files.
    /// </summary>
    /// <exception cref="HttpRequestException">
    /// GitHub could not be reached, failed, or refused for a while (a rate limit); also when the file list's download fails, other than for a list that is not there.
    /// </exception>
    /// <exception cref="TaskCanceledException">GitHub did not answer in time.</exception>
    /// <exception cref="JsonException">An answer was not what GitHub answers.</exception>
    public async Task<(ReleaseLookup Lookup, GitHubRelease? Release)> FindLatestReleaseAsync(string repository, CancellationToken cancellationToken)
    {
        using HttpResponseMessage releaseResponse = await AskGitHubAsync($"repos/{repository}/releases/latest", cancellationToken);
        if (releaseResponse.StatusCode == HttpStatusCode.NotFound)
            return (await RepositoryExistsAsync(repository, cancellationToken) ? ReleaseLookup.NoRelease : ReleaseLookup.Unreachable, null);

        releaseResponse.EnsureSuccessStatusCode();
        using JsonDocument release = await ReadJsonAsync(releaseResponse, cancellationToken);
        JsonElement root = release.RootElement;
        string tag = ReadString(root, "tag_name");
        string? name = ReadOptionalString(root, "name");

        string? commit = await FindTagCommitAsync(repository, tag, cancellationToken);
        if (commit is null)
            return (ReleaseLookup.Unreachable, null);

        ReleaseInfo releaseInfo = new ReleaseInfo
        {
            Tag = tag,
            Name = string.IsNullOrWhiteSpace(name) ? tag : name,
            Commit = commit,
            PageUrl = ReadString(root, "html_url"),
            PublishedAt = root.TryGetProperty("published_at", out JsonElement publishedElement) && publishedElement.ValueKind == JsonValueKind.String && publishedElement.TryGetDateTimeOffset(out DateTimeOffset publishedAt)
                ? publishedAt
                : null
        };

        IReadOnlyDictionary<string, GitHubReleaseFile> files = await ReadFilesAsync(root, commit, cancellationToken);

        return (ReleaseLookup.Found, new GitHubRelease(releaseInfo, files));
    }

    /// <summary>
    /// How the build created from <paramref name="buildCommit"/> compares with the release created from <paramref name="releaseCommit"/>:
    ///  <see cref="BuildFreshness.Unknown"/> when the two went separate ways.
    /// Null when GitHub gave no comparison: it does not know the build's commit (not pushed yet), or refused (a rate limit); that may change, so it is not an answer to keep.
    /// </summary>
    /// <exception cref="HttpRequestException">GitHub could not be reached, or failed.</exception>
    /// <exception cref="TaskCanceledException">GitHub did not answer in time.</exception>
    /// <exception cref="JsonException">The answer was not what GitHub answers.</exception>
    public async Task<BuildFreshness?> CompareAsync(string repository, string buildCommit, string releaseCommit, CancellationToken cancellationToken)
    {
        if (string.Equals(buildCommit, releaseCommit, StringComparison.OrdinalIgnoreCase))
            return BuildFreshness.UpToDate;

        using HttpResponseMessage response = await AskGitHubAsync($"repos/{repository}/compare/{buildCommit}...{releaseCommit}", cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        using JsonDocument comparison = await ReadJsonAsync(response, cancellationToken);
        string status = ReadString(comparison.RootElement, "status");

        return FreshnessByCompareStatus.GetValueOrDefault(status, BuildFreshness.Unknown);
    }

    // A question to GitHub's REST API; the client's time limit (RequestTimeout) covers the whole answer.
    private async Task<HttpResponseMessage> AskGitHubAsync(string path, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, new Uri(_gitHubApiUri, path));
        request.Headers.UserAgent.ParseAdd(UserAgent);
        request.Headers.Accept.ParseAdd(GitHubMediaType);

        return await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
    }

    // GitHub answers a repository it does not show as not found; any other failure may pass, and throws.
    private async Task<bool> RepositoryExistsAsync(string repository, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await AskGitHubAsync($"repos/{repository}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }

    // A tag can be a lightweight or an annotated one; asked as a commit, GitHub answers the commit either way.
    // A tag GitHub does not have is answered as not found, or as a commit it cannot process; any other failure may pass, and throws.
    private async Task<string?> FindTagCommitAsync(string repository, string tag, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await AskGitHubAsync($"repos/{repository}/commits/{Uri.EscapeDataString(tag)}", cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
            return null;

        response.EnsureSuccessStatusCode();

        using JsonDocument commit = await ReadJsonAsync(response, cancellationToken);

        return ReadString(commit.RootElement, "sha");
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);

        return await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
    }

    private async Task<IReadOnlyDictionary<string, GitHubReleaseFile>> ReadFilesAsync(JsonElement release, string releaseCommit, CancellationToken cancellationToken)
    {
        Dictionary<string, GitHubAsset> assetsByName = ReadAssets(release);
        if (!assetsByName.TryGetValue(FileListName, out GitHubAsset? fileListAsset) || fileListAsset.Size > LargestFileListSize)
            return new Dictionary<string, GitHubReleaseFile>();

        byte[]? fileList = await DownloadFileListAsync(fileListAsset.DownloadAddress, cancellationToken);
        if (fileList is null)
            return new Dictionary<string, GitHubReleaseFile>();

        if (fileListAsset.Sha256 is string fileListDigest && fileListDigest != Convert.ToHexStringLower(SHA256.HashData(fileList)))
            return new Dictionary<string, GitHubReleaseFile>();

        try
        {
            // An editor may start the list with a byte order mark, which the parser does not skip in a byte array.
            ReadOnlyMemory<byte> json = fileList.AsSpan().StartsWith(Utf8ByteOrderMark) ? fileList.AsMemory(Utf8ByteOrderMark.Length) : fileList;
            using JsonDocument document = JsonDocument.Parse(json);

            return ReadFileList(document.RootElement, releaseCommit, assetsByName);
        }
        catch (JsonException)
        {
            return new Dictionary<string, GitHubReleaseFile>();
        }
    }

    // The release's files that can be downloaded safely, over HTTPS (or http, when allowed), by their names.
    private Dictionary<string, GitHubAsset> ReadAssets(JsonElement release)
    {
        Dictionary<string, GitHubAsset> assetsByName = new Dictionary<string, GitHubAsset>(StringComparer.Ordinal);
        if (!release.TryGetProperty("assets", out JsonElement assets) || assets.ValueKind != JsonValueKind.Array)
            return assetsByName;

        foreach (JsonElement asset in assets.EnumerateArray())
        {
            if (asset.ValueKind != JsonValueKind.Object || ReadOptionalString(asset, "name") is not string name || ReadSize(asset) is not long size)
                continue;

            if (!Uri.TryCreate(ReadOptionalString(asset, "browser_download_url"), UriKind.Absolute, out Uri? downloadAddress) || !IsAllowedScheme(downloadAddress))
                continue;

            // GitHub gives a digest only for files uploaded since it started to.
            string? digest = ReadOptionalString(asset, "digest");
            string? sha256 = digest is not null && digest.StartsWith(Sha256DigestPrefix, StringComparison.OrdinalIgnoreCase) ? ReadSha256(digest[Sha256DigestPrefix.Length..]) : null;
            assetsByName.TryAdd(name, new GitHubAsset(size, downloadAddress, sha256));
        }

        return assetsByName;
    }

    // Null when the list is not there, or is larger than a file list is.
    // Read as it arrives, so a large body is not held; the time limit covers the body too, as it covers the headers.
    // A host that fails, or does not send the list in time, throws as GitHub failing does.
    private async Task<byte[]?> DownloadFileListAsync(Uri downloadAddress, CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, downloadAddress);
            request.Headers.UserAgent.ParseAdd(UserAgent);
            request.Headers.Accept.ParseAdd("application/octet-stream");
            using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            await using Stream content = await response.Content.ReadAsStreamAsync(timeout.Token);
            using MemoryStream fileList = new MemoryStream();
            byte[] buffer = new byte[8192];
            int read;
            while ((read = await content.ReadAsync(buffer, timeout.Token)) > 0)
            {
                fileList.Write(buffer, 0, read);
                if (fileList.Length > LargestFileListSize)
                    return null;
            }

            return fileList.ToArray();
        }
        catch (OperationCanceledException exception) when (exception is not TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new TaskCanceledException("The download host did not send the file list in time.", exception);
        }
    }

    private bool IsAllowedScheme(Uri address) =>
        address.Scheme == Uri.UriSchemeHttps || (_allowsHttp && address.Scheme == Uri.UriSchemeHttp);

    private static Dictionary<string, GitHubReleaseFile> ReadFileList(JsonElement fileList, string releaseCommit, IReadOnlyDictionary<string, GitHubAsset> assetsByName)
    {
        Dictionary<string, GitHubReleaseFile> files = [];
        if (fileList.ValueKind != JsonValueKind.Object)
            return files;

        if (!fileList.TryGetProperty("format", out JsonElement formatElement) || formatElement.ValueKind != JsonValueKind.Number || !formatElement.TryGetInt32(out int format) || format != FileListFormat)
            return files;

        // A list copied from another release would offer that release's files as this one's.
        if (!string.Equals(ReadOptionalString(fileList, "commit"), releaseCommit, StringComparison.OrdinalIgnoreCase))
            return files;

        if (!fileList.TryGetProperty("files", out JsonElement listedFiles) || listedFiles.ValueKind != JsonValueKind.Object)
            return files;

        foreach (JsonProperty listedFile in listedFiles.EnumerateObject())
        {
            if (KnownKinds.Contains(listedFile.Name) && ReadListedFile(listedFile.Value, assetsByName) is GitHubReleaseFile file)
                files[listedFile.Name] = file;
        }

        return files;
    }

    // Null for a file the release does not have, or has with another size or digest than the list gives.
    private static GitHubReleaseFile? ReadListedFile(JsonElement listedFile, IReadOnlyDictionary<string, GitHubAsset> assetsByName)
    {
        if (listedFile.ValueKind != JsonValueKind.Object || ReadOptionalString(listedFile, "name") is not string name || ReadSize(listedFile) is not long size)
            return null;

        if (!listedFile.TryGetProperty("hashes", out JsonElement hashes) || hashes.ValueKind != JsonValueKind.Object || ReadSha256(ReadOptionalString(hashes, "sha256")) is not string sha256)
            return null;

        if (!assetsByName.TryGetValue(name, out GitHubAsset? asset) || asset.Size != size)
            return null;

        if (asset.Sha256 is not null && asset.Sha256 != sha256)
            return null;

        return new GitHubReleaseFile(name, size, asset.DownloadAddress, sha256);
    }

    private static long? ReadSize(JsonElement element) =>
        element.TryGetProperty("size", out JsonElement size) && size.ValueKind == JsonValueKind.Number && size.TryGetInt64(out long bytes) && bytes >= 0 ? bytes : null;

    // A SHA-256 digest as 64 lowercase hexadecimal digits; null for anything else.
    private static string? ReadSha256(string? digest) =>
        digest is not null && digest.Length == Sha256DigestLength && digest.All(Uri.IsHexDigit) ? digest.ToLowerInvariant() : null;

    private static string? ReadOptionalString(JsonElement element, string propertyName) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(propertyName, out JsonElement property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;

    // A property GitHub always sends; a missing one means the answer is not GitHub's.
    private static string ReadString(JsonElement element, string propertyName) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(propertyName, out JsonElement property) && property.ValueKind == JsonValueKind.String
        && property.GetString() is string value
            ? value
            : throw new JsonException($"GitHub's answer has no '{propertyName}'.");

    // A file of the release as GitHub lists it.
    private sealed class GitHubAsset
    {
        public long Size { get; }

        public Uri DownloadAddress { get; }

        /// <summary>
        /// The SHA-256 digest GitHub gives, as 64 lowercase hexadecimal digits; null when it gives none.
        /// </summary>
        public string? Sha256 { get; }

        public GitHubAsset(long size, Uri downloadAddress, string? sha256)
        {
            Size = size;
            DownloadAddress = downloadAddress;
            Sha256 = sha256;
        }
    }
}
