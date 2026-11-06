using AzurLaneModManager.ApiContract;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// Where the Api looks for the suite's releases.
/// The "Updates" section of the configuration can set "Repository" (the GitHub repository as "owner/name", default <see cref="DefaultRepository"/>; "none" checks
///  nothing) and "CheckInterval" (how long an answer from GitHub is kept, default six hours).
/// An answer that GitHub could not give is kept for a quarter of an hour, so a GitHub that cannot be reached is not asked on every request.
/// </summary>
public sealed class UpdateSettings
{
    public const string DefaultRepository = AppIdentity.Repository;

    private const string SectionName = "Updates";
    private const string RepositoryKey = "Repository";
    private const string CheckIntervalKey = "CheckInterval";
    private const string NoRepository = "none";
    private static readonly TimeSpan DefaultCheckInterval = TimeSpan.FromHours(6);
    private static readonly TimeSpan FailedCheckInterval = TimeSpan.FromMinutes(15);

    /// <summary>
    /// The repository as "owner/name", or null when nothing is to be checked.
    /// </summary>
    public string? Repository { get; }

    public TimeSpan CheckInterval { get; }

    public TimeSpan FailedCheckRetryInterval { get; }

    public UpdateSettings(string? repository, TimeSpan checkInterval, TimeSpan failedCheckRetryInterval)
    {
        Repository = repository;
        CheckInterval = checkInterval;
        FailedCheckRetryInterval = failedCheckRetryInterval;
    }

    /// <summary>
    /// Reads the settings from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <exception cref="InvalidOperationException">
        /// The repository is not "owner/name", or the check interval is not a positive time span.
        /// </exception>
        public static UpdateSettings FromConfiguration(IConfiguration configuration)
        {
            IConfigurationSection section = configuration.GetSection(SectionName);
            string repository = section.GetValue(RepositoryKey, DefaultRepository) ?? DefaultRepository;
            TimeSpan checkInterval = section.GetValue(CheckIntervalKey, DefaultCheckInterval);

            if (checkInterval <= TimeSpan.Zero)
                throw new InvalidOperationException($"The update check interval {checkInterval} (setting '{SectionName}:{CheckIntervalKey}') must be longer than zero.");

            if (string.Equals(repository, NoRepository, StringComparison.OrdinalIgnoreCase))
                return new UpdateSettings(null, checkInterval, FailedCheckInterval);

            string[] parts = repository.Split('/');
            if (parts.Length != 2 || parts.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException($"The repository '{repository}' (setting '{SectionName}:{RepositoryKey}') is not 'owner/name'.");

            return new UpdateSettings(repository, checkInterval, FailedCheckInterval);
        }
    }
}
