using AzurLaneModManager.ApiContract;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// Where the Api looks for the suite's releases.
/// The "Updates" section of the configuration can set "Repository" (the GitHub repository as "owner/name", default <see cref="DefaultRepository"/>; "none" checks
///  nothing), "CheckInterval" (how long an answer from GitHub is kept, default six hours) and "DownloadReleaseFiles" (whether the release's files are downloaded as soon
///  as a release newer than the Api is found, default true; otherwise a file is downloaded when an app first asks for it).
/// A debug build also reads "GitHubApiAddress": an http or https address that answers as GitHub's REST API does, to test updates without GitHub; a release build never
///  takes another update source.
/// An answer that GitHub could not give is kept for a quarter of an hour, so a GitHub that cannot be reached is not asked on every request.
/// </summary>
public sealed class UpdateSettings
{
    public const string DefaultRepository = AppIdentity.Repository;

    private const string SectionName = "Updates";
    private const string RepositoryKey = "Repository";
    private const string CheckIntervalKey = "CheckInterval";
    private const string GitHubApiAddressKey = "GitHubApiAddress";
    private const string DownloadReleaseFilesKey = "DownloadReleaseFiles";
    private const string NoRepository = "none";
    private static readonly TimeSpan DefaultCheckInterval = TimeSpan.FromHours(6);
    private static readonly TimeSpan FailedCheckInterval = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan DefaultReleaseFileStallTimeout = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The repository as "owner/name", or null when nothing is to be checked.
    /// </summary>
    public string? Repository { get; }

    public TimeSpan CheckInterval { get; }

    public TimeSpan FailedCheckRetryInterval { get; }

    /// <summary>
    /// The address that answers in place of GitHub's REST API, ending with a slash; null for GitHub itself.
    /// </summary>
    public Uri? GitHubApiAddress { get; }

    /// <summary>
    /// Whether the release's files are downloaded as soon as a release newer than the Api's build is found.
    /// </summary>
    public bool DownloadsReleaseFiles { get; }

    /// <summary>
    /// How long a download of a release's file may receive nothing before it fails; a minute, unless a test sets it.
    /// </summary>
    public TimeSpan ReleaseFileStallTimeout { get; }

    public UpdateSettings(string? repository, TimeSpan checkInterval, TimeSpan failedCheckRetryInterval, Uri? gitHubApiAddress = null, bool downloadsReleaseFiles = true, TimeSpan? releaseFileStallTimeout = null)
    {
        Repository = repository;
        CheckInterval = checkInterval;
        FailedCheckRetryInterval = failedCheckRetryInterval;
        GitHubApiAddress = gitHubApiAddress;
        DownloadsReleaseFiles = downloadsReleaseFiles;
        ReleaseFileStallTimeout = releaseFileStallTimeout ?? DefaultReleaseFileStallTimeout;
    }

    /// <summary>
    /// Reads the settings from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <exception cref="InvalidOperationException">
        /// The repository is not "owner/name", the check interval is not a positive time span, or the address in place of GitHub's is not an http or https address.
        /// </exception>
        public static UpdateSettings FromConfiguration(IConfiguration configuration)
        {
            IConfigurationSection section = configuration.GetSection(SectionName);
            string repository = section.GetValue(RepositoryKey, DefaultRepository) ?? DefaultRepository;
            TimeSpan checkInterval = section.GetValue(CheckIntervalKey, DefaultCheckInterval);

            if (checkInterval <= TimeSpan.Zero)
                throw new InvalidOperationException($"The update check interval {checkInterval} (setting '{SectionName}:{CheckIntervalKey}') must be longer than zero.");

            Uri? gitHubApiAddress = ReadGitHubApiAddress(section);
            bool downloadsReleaseFiles = section.GetValue(DownloadReleaseFilesKey, true);
            if (string.Equals(repository, NoRepository, StringComparison.OrdinalIgnoreCase))
                return new UpdateSettings(null, checkInterval, FailedCheckInterval, gitHubApiAddress, downloadsReleaseFiles);

            string[] parts = repository.Split('/');
            if (parts.Length != 2 || parts.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException($"The repository '{repository}' (setting '{SectionName}:{RepositoryKey}') is not 'owner/name'.");

            return new UpdateSettings(repository, checkInterval, FailedCheckInterval, gitHubApiAddress, downloadsReleaseFiles);
        }

        // Without the ending slash, the last part of the address would be replaced by a route instead of followed by it.
        private static Uri? ReadGitHubApiAddress(IConfigurationSection section)
        {
#if DEBUG
            string? address = section.GetValue<string?>(GitHubApiAddressKey, null);
            if (address is null)
                return null;

            if (!address.EndsWith('/'))
                address += '/';
            if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? gitHubApiAddress) || (gitHubApiAddress.Scheme != Uri.UriSchemeHttps && gitHubApiAddress.Scheme != Uri.UriSchemeHttp))
                throw new InvalidOperationException($"The address in place of GitHub's '{address}' (setting '{SectionName}:{GitHubApiAddressKey}') is not an http or https address.");

            return gitHubApiAddress;
#else
            return null;
#endif
        }
    }
}
