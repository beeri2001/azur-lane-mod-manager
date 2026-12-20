namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// A clock that stands still at the time a test sets.
/// </summary>
internal sealed class SettableTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() =>
        UtcNow;
}
