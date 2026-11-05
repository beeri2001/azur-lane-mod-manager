using System.Net;
using System.Text.Json;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// Asks GitHub's REST API about the suite's repository: its latest release (with the commit its tag points at), and how a
/// build's commit compares with it. Without a token, so it only sees a public repository, and GitHub allows 60 questions
/// an hour from one address; <see cref="LatestVersionService"/> keeps the answers.
/// </summary>
public sealed class GitHubReleaseClient
{
    private static readonly Uri GitHubApiUri = new Uri("https://api.github.com/");
    private static readonly IReadOnlyDictionary<string, BuildFreshness> FreshnessByCompareStatus = new Dictionary<string, BuildFreshness>
    {
        // GitHub compares base (the build) with head (the release): "ahead" means the release has commits the build has not.
        ["ahead"] = BuildFreshness.Outdated,
        ["identical"] = BuildFreshness.UpToDate,
        ["behind"] = BuildFreshness.UpToDate,
        ["diverged"] = BuildFreshness.Unknown
    };

    private readonly HttpClient _httpClient;

    public GitHubReleaseClient(HttpClient httpClient)
    {
        _httpClient = httpClient;

        _httpClient.BaseAddress ??= GitHubApiUri;
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("AzurLaneModManager");
        _httpClient.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    /// <summary>
    /// The latest release of <paramref name="repository"/> ("owner/name"), as GitHub decides it; with
    /// <see cref="ReleaseLookup.NoRelease"/> when the repository has none, or <see cref="ReleaseLookup.Unreachable"/>
    /// when GitHub does not show it (it is private, or does not exist).
    /// </summary>
    /// <exception cref="HttpRequestException">GitHub could not be reached, or failed.</exception>
    /// <exception cref="TaskCanceledException">GitHub did not answer in time.</exception>
    /// <exception cref="JsonException">An answer was not what GitHub answers.</exception>
    public async Task<(ReleaseLookup Lookup, ReleaseInfo? Release)> FindLatestReleaseAsync(string repository, CancellationToken cancellationToken)
    {
        using HttpResponseMessage releaseResponse = await _httpClient.GetAsync($"repos/{repository}/releases/latest", cancellationToken);
        if (releaseResponse.StatusCode == HttpStatusCode.NotFound)
            return (await RepositoryExistsAsync(repository, cancellationToken) ? ReleaseLookup.NoRelease : ReleaseLookup.Unreachable, null);

        if (!releaseResponse.IsSuccessStatusCode)
            return (ReleaseLookup.Unreachable, null);

        using JsonDocument release = await ReadJsonAsync(releaseResponse, cancellationToken);
        JsonElement root = release.RootElement;
        string tag = ReadString(root, "tag_name");
        string? name = root.TryGetProperty("name", out JsonElement nameElement) && nameElement.ValueKind == JsonValueKind.String ? nameElement.GetString() : null;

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

        return (ReleaseLookup.Found, releaseInfo);
    }

    /// <summary>
    /// How the build created from <paramref name="buildCommit"/> compares with the release created from
    /// <paramref name="releaseCommit"/>: <see cref="BuildFreshness.Unknown"/> when the two went separate ways. Null when
    /// GitHub gave no comparison: it does not know the build's commit (not pushed yet), or refused (a rate limit); that
    /// may change, so it is not an answer to keep.
    /// </summary>
    /// <exception cref="HttpRequestException">GitHub could not be reached, or failed.</exception>
    /// <exception cref="TaskCanceledException">GitHub did not answer in time.</exception>
    /// <exception cref="JsonException">The answer was not what GitHub answers.</exception>
    public async Task<BuildFreshness?> CompareAsync(string repository, string buildCommit, string releaseCommit, CancellationToken cancellationToken)
    {
        if (string.Equals(buildCommit, releaseCommit, StringComparison.OrdinalIgnoreCase))
            return BuildFreshness.UpToDate;

        using HttpResponseMessage response = await _httpClient.GetAsync($"repos/{repository}/compare/{buildCommit}...{releaseCommit}", cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        using JsonDocument comparison = await ReadJsonAsync(response, cancellationToken);
        string status = ReadString(comparison.RootElement, "status");

        return FreshnessByCompareStatus.GetValueOrDefault(status, BuildFreshness.Unknown);
    }

    private async Task<bool> RepositoryExistsAsync(string repository, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync($"repos/{repository}", cancellationToken);

        return response.IsSuccessStatusCode;
    }

    // A tag can be a lightweight or an annotated one; asked as a commit, GitHub answers the commit either way.
    private async Task<string?> FindTagCommitAsync(string repository, string tag, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync($"repos/{repository}/commits/{Uri.EscapeDataString(tag)}", cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        using JsonDocument commit = await ReadJsonAsync(response, cancellationToken);

        return ReadString(commit.RootElement, "sha");
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);

        return await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
    }

    // A property GitHub always sends; a missing one means the answer is not GitHub's.
    private static string ReadString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out JsonElement property) && property.ValueKind == JsonValueKind.String && property.GetString() is string value
            ? value
            : throw new JsonException($"GitHub's answer has no '{propertyName}'.");
}
