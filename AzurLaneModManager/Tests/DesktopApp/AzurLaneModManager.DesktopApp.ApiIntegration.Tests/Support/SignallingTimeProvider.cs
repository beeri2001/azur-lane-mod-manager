using Microsoft.Extensions.Time.Testing;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// A clock that only moves when the test advances it, and says when a wait started on it, so the test advances it only once the wait is there to end.
/// </summary>
public sealed class SignallingTimeProvider : FakeTimeProvider
{
    private readonly TaskCompletionSource _timerCreated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completes once the first timer (a <see cref="Task.Delay(TimeSpan, TimeProvider)"/> among them) was created.
    /// </summary>
    public Task TimerCreated => _timerCreated.Task;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ITimer timer = base.CreateTimer(callback, state, dueTime, period);
        _timerCreated.TrySetResult();

        return timer;
    }
}
