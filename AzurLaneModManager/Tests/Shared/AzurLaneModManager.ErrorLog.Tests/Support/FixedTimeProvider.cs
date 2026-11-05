namespace AzurLaneModManager.ErrorLog.Tests.Support;

/// <summary>
/// A clock that always says the same time, in a time zone of the test's choosing, so a test does not depend on when or
/// where it runs.
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _utcNow;
    private readonly TimeZoneInfo _localTimeZone;

    public FixedTimeProvider(DateTimeOffset utcNow, TimeSpan localOffset)
    {
        _utcNow = utcNow;

        _localTimeZone = TimeZoneInfo.CreateCustomTimeZone("Test", localOffset, "Test", "Test");
    }

    public override TimeZoneInfo LocalTimeZone => _localTimeZone;

    public override DateTimeOffset GetUtcNow() =>
        _utcNow;
}
