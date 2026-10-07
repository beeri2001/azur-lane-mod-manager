using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Mvvm.Tests.Support;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.Mvvm.Tests;

public sealed class ProgressRefreshThrottleTests
{
    private readonly List<Exception> _handlerFailures = [];
    private readonly EventBus _eventBus;
    private readonly ManualMainThread _mainThread = new ManualMainThread();
    private readonly RecordingErrorReporter _errorReporter = new RecordingErrorReporter();

    public ProgressRefreshThrottleTests()
    {
        _eventBus = new EventBus(null, HandlerFailed);
    }

    [Fact]
    public void ManyEventsBeforeTheMainThreadRunsPostOneRefresh()
    {
        int refreshCount = 0;
        using ProgressRefreshThrottle throttle = CreateThrottle(Refresh);

        for (int index = 0; index < 100; index++)
            PublishProgressChanged();

        Assert.Equal(1, _mainThread.PendingCount);

        _mainThread.RunPending();

        Assert.Equal(1, refreshCount);
        Assert.Equal(0, _mainThread.PendingCount);
        Assert.Empty(_handlerFailures);

        void Refresh() =>
            refreshCount++;
    }

    [Fact]
    public void TheNextEventAfterARefreshPostsAgain()
    {
        int refreshCount = 0;
        using ProgressRefreshThrottle throttle = CreateThrottle(Refresh);

        PublishProgressChanged();
        _mainThread.RunPending();
        PublishProgressChanged();

        Assert.Equal(1, _mainThread.PendingCount);

        _mainThread.RunPending();

        Assert.Equal(2, refreshCount);

        void Refresh() =>
            refreshCount++;
    }

    [Fact]
    public void AnEventDuringTheRefreshPostsAnotherRefresh()
    {
        int refreshCount = 0;
        using ProgressRefreshThrottle throttle = CreateThrottle(Refresh);

        PublishProgressChanged();
        _mainThread.RunPending();

        Assert.Equal(1, refreshCount);
        Assert.Equal(1, _mainThread.PendingCount);

        _mainThread.RunPending();

        Assert.Equal(2, refreshCount);
        Assert.Equal(0, _mainThread.PendingCount);

        void Refresh()
        {
            refreshCount++;
            if (refreshCount == 1)
                PublishProgressChanged();
        }
    }

    [Fact]
    public void TheRefreshReadsTheLatestProgressFromTheService()
    {
        ProgressService progressService = new ProgressService(_eventBus);
        List<int> operationCounts = [];
        using ProgressRefreshThrottle throttle = CreateThrottle(Refresh);

        using ProgressOperation first = progressService.StartOperation(TestKind.First);
        using ProgressOperation second = progressService.StartOperation(TestKind.Second);

        Assert.Equal(1, _mainThread.PendingCount);

        _mainThread.RunPending();

        Assert.Equal([2], operationCounts);

        void Refresh() =>
            operationCounts.Add(progressService.GetOperations().Count);
    }

    [Fact]
    public async Task ManyThreadsPublishingAtOnceLeaveOneRefreshPending()
    {
        const int threadCount = 8;
        const int eventsPerThread = 1000;
        int refreshCount = 0;
        using ProgressRefreshThrottle throttle = CreateThrottle(Refresh);
        TaskCompletionSource start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        List<Task> publishers = [];
        for (int index = 0; index < threadCount; index++)
            publishers.Add(Task.Run(PublishManyAsync, TestContext.Current.CancellationToken));

        start.SetResult();
        await Task.WhenAll(publishers).WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        // Nothing ran the main thread meanwhile, so the first event's refresh is still waiting and no other was posted.
        Assert.Equal(1, _mainThread.PendingCount);

        _mainThread.RunPending();

        Assert.Equal(0, _mainThread.PendingCount);
        Assert.Equal(1, refreshCount);
        Assert.Empty(_handlerFailures);

        void Refresh() =>
            refreshCount++;

        async Task PublishManyAsync()
        {
            await start.Task;
            for (int eventIndex = 0; eventIndex < eventsPerThread; eventIndex++)
                PublishProgressChanged();
        }
    }

    [Fact]
    public void AThrowingRefreshIsReportedAndTheNextEventPostsAgain()
    {
        InvalidOperationException thrown = new InvalidOperationException("refresh boom");
        int refreshCount = 0;
        using ProgressRefreshThrottle throttle = CreateThrottle(Refresh);

        PublishProgressChanged();
        _mainThread.RunPending();

        RecordingErrorReporter.ErrorReport report = Assert.Single(_errorReporter.Reports);
        Assert.Same(thrown, report.Exception);
        Assert.Equal("Showing the progress", report.What);

        PublishProgressChanged();

        Assert.Equal(1, _mainThread.PendingCount);

        _mainThread.RunPending();

        Assert.Equal(2, refreshCount);
        Assert.Single(_errorReporter.Reports);

        void Refresh()
        {
            refreshCount++;
            if (refreshCount == 1)
                throw thrown;
        }
    }

    [Fact]
    public void AfterDisposeNothingIsPostedOrRefreshed()
    {
        int refreshCount = 0;
        ProgressRefreshThrottle throttle = CreateThrottle(Refresh);

        PublishProgressChanged();
        throttle.Dispose();
        throttle.Dispose();
        PublishProgressChanged();

        Assert.Equal(1, _mainThread.PendingCount);

        _mainThread.RunPending();

        Assert.Equal(0, refreshCount);
        Assert.Equal(0, _mainThread.PendingCount);

        PublishProgressChanged();

        Assert.Equal(0, _mainThread.PendingCount);

        void Refresh() =>
            refreshCount++;
    }

    private ProgressRefreshThrottle CreateThrottle(Action refresh) =>
        new ProgressRefreshThrottle(_eventBus, _mainThread.Post, refresh, _errorReporter);

    private void PublishProgressChanged() =>
        _eventBus.Publish(new ProgressChanged(Guid.NewGuid(), TestKind.First, false));

    private void HandlerFailed(Exception exception)
    {
        lock (_handlerFailures)
        {
            _handlerFailures.Add(exception);
        }
    }

    private enum TestKind
    {
        #region Test kinds

        First = 10,
        Second = 11

        #endregion
    }
}
