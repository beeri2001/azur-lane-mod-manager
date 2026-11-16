namespace AzurLaneModManager.Api.FetchableResources.Tests;

/// <summary>
/// A clock that always says the same time, so a test can check the time that was recorded.
/// </summary>
public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _utcNow;

    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        _utcNow = utcNow;
    }

    public override DateTimeOffset GetUtcNow() =>
        _utcNow;
}
