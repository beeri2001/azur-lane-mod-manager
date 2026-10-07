using AzurLaneModManager.Core.Events;

namespace AzurLaneModManager.Progress.Tests;

public sealed class ProgressServiceTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public void StartingAnOperationListsItAndPublishesAnEvent()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        Guid modId = Guid.NewGuid();

        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Install, modId);

        ProgressSnapshot? snapshot = recorder.ProgressService.GetOperation(operation.Id);
        Assert.NotNull(snapshot);
        Assert.Equal(operation.Id, snapshot.OperationId);
        Assert.Equal(TestProgressArea.Install, snapshot.Area);
        Assert.Equal(modId, snapshot.ModId);
        Assert.Equal(0, snapshot.TotalCount);
        Assert.Empty(snapshot.Groups);
        Assert.Empty(snapshot.Steps);
        ProgressChanged progressChanged = Assert.Single(recorder.Events);
        Assert.Equal(operation.Id, progressChanged.OperationId);
        Assert.Equal(TestProgressArea.Install, progressChanged.Area);
        Assert.False(progressChanged.HasEnded);
    }

    [Fact]
    public void CountsPlannedInProgressAndDoneSteps()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.VerifyInstalled);
        Guid modId = Guid.NewGuid();
        ProgressStep firstStep = operation.AddStep(modId);
        ProgressStep secondStep = operation.AddStep();
        operation.AddStep();

        firstStep.Start();
        firstStep.Finish();
        secondStep.Start();

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;
        Assert.Equal(1, snapshot.PlannedCount);
        Assert.Equal(1, snapshot.InProgressCount);
        Assert.Equal(1, snapshot.DoneCount);
        Assert.Equal(3, snapshot.TotalCount);
        Assert.Equal(
            [ProgressStepState.Done, ProgressStepState.InProgress, ProgressStepState.Planned],
            snapshot.Steps.Select(step => step.State));
        Assert.Equal(modId, snapshot.Steps[0].ModId);
        Assert.Null(snapshot.Steps[1].ModId);
    }

    [Fact]
    public void NestedGroupsCountsAddUpToTheParent()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        ProgressGroup modListGroup = operation.AddGroup(TestProgressArea.SyncModList);
        ProgressGroup downloadsGroup = operation.AddGroup(TestProgressArea.SyncDownloads);
        Guid modId = Guid.NewGuid();
        ProgressGroup modGroup = downloadsGroup.AddGroup(TestProgressArea.SyncDownloads, modId);
        modListGroup.AddStep().Finish();
        downloadsGroup.AddStep().Start();
        modGroup.AddStep().Finish();
        modGroup.AddStep();
        operation.AddStep();

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;

        Assert.Equal(2, snapshot.PlannedCount);
        Assert.Equal(1, snapshot.InProgressCount);
        Assert.Equal(2, snapshot.DoneCount);
        Assert.Equal(5, snapshot.TotalCount);
        Assert.Single(snapshot.Steps);
        Assert.Equal(2, snapshot.Groups.Count);
        ProgressSnapshot modListSnapshot = snapshot.Groups[0];
        Assert.Equal(TestProgressArea.SyncModList, modListSnapshot.Area);
        Assert.Equal(operation.Id, modListSnapshot.OperationId);
        Assert.Equal(1, modListSnapshot.DoneCount);
        Assert.Equal(1, modListSnapshot.TotalCount);
        ProgressSnapshot downloadsSnapshot = snapshot.Groups[1];
        Assert.Equal(TestProgressArea.SyncDownloads, downloadsSnapshot.Area);
        Assert.Equal(3, downloadsSnapshot.TotalCount);
        Assert.Equal(1, downloadsSnapshot.InProgressCount);
        Assert.Single(downloadsSnapshot.Steps);
        ProgressSnapshot modSnapshot = Assert.Single(downloadsSnapshot.Groups);
        Assert.Equal(modId, modSnapshot.ModId);
        Assert.Equal(operation.Id, modSnapshot.OperationId);
        Assert.Equal(1, modSnapshot.PlannedCount);
        Assert.Equal(1, modSnapshot.DoneCount);
        Assert.Equal(2, modSnapshot.TotalCount);
    }

    [Fact]
    public void TheTotalGrowsWhenStepsAreAddedWhileRunning()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        operation.AddStep().Finish();

        ProgressSnapshot before = recorder.ProgressService.GetOperation(operation.Id)!;
        ProgressGroup downloadsGroup = operation.AddGroup(TestProgressArea.SyncDownloads);
        downloadsGroup.AddStep();
        downloadsGroup.AddStep();
        ProgressSnapshot after = recorder.ProgressService.GetOperation(operation.Id)!;

        Assert.Equal(1, before.TotalCount);
        Assert.Equal(1, before.DoneCount);
        Assert.Equal(3, after.TotalCount);
        Assert.Equal(1, after.DoneCount);
        Assert.Equal(2, after.PlannedCount);
    }

    [Fact]
    public void AStepCanBeFinishedStraightFromPlanned()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Install);
        ProgressStep step = operation.AddStep();
        int eventCountBefore = recorder.Events.Count;

        step.Finish();

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;
        Assert.Equal(1, snapshot.DoneCount);
        Assert.Equal(0, snapshot.PlannedCount);
        Assert.Equal(eventCountBefore + 1, recorder.Events.Count);
    }

    [Fact]
    public void ARepeatedOrBackwardCallChangesNothingAndPublishesNothing()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Install);
        ProgressStep startedStep = operation.AddStep();
        ProgressStep finishedStep = operation.AddStep();
        startedStep.Start();
        finishedStep.Finish();
        int eventCountBefore = recorder.Events.Count;

        startedStep.Start();
        finishedStep.Finish();
        finishedStep.Start();

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;
        Assert.Equal(1, snapshot.InProgressCount);
        Assert.Equal(1, snapshot.DoneCount);
        Assert.Equal(eventCountBefore, recorder.Events.Count);
    }

    [Fact]
    public void PublishesAnEventForEveryChange()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressArea.SyncCatalog);
        ProgressStep step = group.AddStep();
        step.Start();
        step.Finish();
        operation.Dispose();

        Assert.Equal(6, recorder.Events.Count);
        Assert.All(recorder.Events, progressChanged => Assert.Equal(operation.Id, progressChanged.OperationId));
        Assert.All(recorder.Events, progressChanged => Assert.Equal(TestProgressArea.Sync, progressChanged.Area));
        Assert.Equal([false, false, false, false, false, true], recorder.Events.Select(progressChanged => progressChanged.HasEnded));
    }

    [Fact]
    public void EndingAnOperationRemovesItAndPublishesAnEndEventOnce()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Uninstall);

        operation.Dispose();
        operation.Dispose();

        Assert.Null(recorder.ProgressService.GetOperation(operation.Id));
        Assert.Empty(recorder.ProgressService.GetOperations());
        Assert.Equal(2, recorder.Events.Count);
        ProgressChanged endEvent = recorder.Events[1];
        Assert.Equal(operation.Id, endEvent.OperationId);
        Assert.Equal(TestProgressArea.Uninstall, endEvent.Area);
        Assert.True(endEvent.HasEnded);
    }

    [Fact]
    public void CallsAfterTheOperationEndedAreIgnoredWithoutEvents()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressArea.SyncDownloads);
        ProgressStep plannedStep = group.AddStep();
        ProgressStep startedStep = group.AddStep();
        startedStep.Start();
        operation.Dispose();
        int eventCountAfterEnd = recorder.Events.Count;

        plannedStep.Start();
        startedStep.Finish();
        ProgressGroup lateGroup = group.AddGroup(TestProgressArea.SyncCatalog);
        lateGroup.AddStep().Finish();
        operation.AddStep().Finish();

        Assert.Equal(eventCountAfterEnd, recorder.Events.Count);
        Assert.Null(recorder.ProgressService.GetOperation(operation.Id));
        Assert.Empty(recorder.ProgressService.GetOperations());
    }

    [Fact]
    public void ListsSeveralOperationsInTheOrderTheyStarted()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation firstOperation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        using ProgressOperation secondOperation = recorder.ProgressService.StartOperation(TestProgressArea.Install, Guid.NewGuid());
        using ProgressOperation thirdOperation = recorder.ProgressService.StartOperation(TestProgressArea.VerifyInstalled);
        secondOperation.Dispose();
        using ProgressOperation fourthOperation = recorder.ProgressService.StartOperation(TestProgressArea.Uninstall, Guid.NewGuid());

        IReadOnlyList<ProgressSnapshot> snapshots = recorder.ProgressService.GetOperations();

        Assert.Equal(
            [firstOperation.Id, thirdOperation.Id, fourthOperation.Id],
            snapshots.Select(snapshot => snapshot.OperationId));
        Assert.Equal(
            [TestProgressArea.Sync, TestProgressArea.VerifyInstalled, TestProgressArea.Uninstall],
            snapshots.Select(snapshot => snapshot.Area));
    }

    [Fact]
    public void GetOperationOfAnUnknownIdIsNull()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);

        Assert.Null(recorder.ProgressService.GetOperation(Guid.NewGuid()));
    }

    [Fact]
    public void ASnapshotDoesNotChangeAfterwards()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressArea.SyncDownloads);
        ProgressStep step = group.AddStep();

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;
        step.Finish();
        group.AddStep();
        operation.AddGroup(TestProgressArea.SyncCatalog);
        operation.AddStep();

        Assert.Equal(1, snapshot.PlannedCount);
        Assert.Equal(0, snapshot.DoneCount);
        Assert.Equal(1, snapshot.TotalCount);
        Assert.Empty(snapshot.Steps);
        ProgressSnapshot groupSnapshot = Assert.Single(snapshot.Groups);
        ProgressStepSnapshot stepSnapshot = Assert.Single(groupSnapshot.Steps);
        Assert.Equal(ProgressStepState.Planned, stepSnapshot.State);
    }

    [Fact]
    public void AreasOfDifferentEnumTypesWithTheSameValueAreToldApart()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation testOperation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        using ProgressOperation otherOperation = recorder.ProgressService.StartOperation(OtherProgressArea.Import);
        ProgressGroup otherGroup = testOperation.AddGroup(OtherProgressArea.Import);

        ProgressSnapshot testSnapshot = recorder.ProgressService.GetOperation(testOperation.Id)!;
        ProgressSnapshot otherSnapshot = recorder.ProgressService.GetOperation(otherOperation.Id)!;

        Assert.Equal((int)TestProgressArea.Sync, (int)OtherProgressArea.Import);
        Assert.Equal(TestProgressArea.Sync, testSnapshot.Area);
        Assert.Equal(OtherProgressArea.Import, otherSnapshot.Area);
        Assert.NotEqual(testSnapshot.Area, otherSnapshot.Area);
        ProgressSnapshot groupSnapshot = Assert.Single(testSnapshot.Groups);
        Assert.Equal(OtherProgressArea.Import, groupSnapshot.Area);
        Assert.Equal(otherGroup.Area, groupSnapshot.Area);
        IReadOnlyList<ProgressChanged> events = recorder.Events;
        Assert.Equal(TestProgressArea.Sync, events[0].Area);
        Assert.Equal(OtherProgressArea.Import, events[1].Area);
        Assert.NotEqual(events[0].Area, events[1].Area);
    }

    [Fact]
    public async Task ConcurrentStepsFromManyThreadsGiveExactCounts()
    {
        const int ThreadCount = 8;
        const int StepsPerThread = 500;
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressArea.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressArea.SyncDownloads);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TaskCompletionSource startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IEnumerable<Task> workerQuery =
            from threadIndex in Enumerable.Range(0, ThreadCount)
            select Task.Run(WorkAsync, cancellationToken);
        List<Task> workers = workerQuery.ToList();

        startGate.SetResult();
        await Task.WhenAll(workers).WaitAsync(WaitTimeout, cancellationToken);

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;
        Assert.Equal(ThreadCount * StepsPerThread, snapshot.TotalCount);
        Assert.Equal(ThreadCount * StepsPerThread, snapshot.DoneCount);
        Assert.Equal(0, snapshot.InProgressCount);
        Assert.Equal(0, snapshot.PlannedCount);
        // The start, the group, and per step its adding, starting and finishing.
        Assert.Equal(2 + 3 * ThreadCount * StepsPerThread, recorder.Events.Count);

        async Task WorkAsync()
        {
            await startGate.Task;
            for (int stepIndex = 0; stepIndex < StepsPerThread; stepIndex++)
            {
                ProgressStep step = group.AddStep();
                step.Start();
                step.Finish();
            }
        }
    }

    // A progress service on a real event bus, recording every ProgressChanged it publishes.
    private sealed class ProgressEventRecorder : IDisposable
    {
        private readonly Lock _lock = new();
        private readonly List<ProgressChanged> _events = [];
        private readonly IDisposable _subscription;

        public ProgressEventRecorder()
        {
            EventBus eventBus = new EventBus(null, HandlerFailed);
            ProgressService = new ProgressService(eventBus);
            _subscription = eventBus.Subscribe<ProgressChanged>(Record);
        }

        public ProgressService ProgressService { get; }

        public IReadOnlyList<ProgressChanged> Events
        {
            get
            {
                lock (_lock)
                {
                    return [.. _events];
                }
            }
        }

        public void Dispose() =>
            _subscription.Dispose();

        private static void HandlerFailed(Exception exception) =>
            throw new InvalidOperationException("A progress event handler failed.", exception);

        private void Record(ProgressChanged progressChanged)
        {
            lock (_lock)
            {
                _events.Add(progressChanged);
            }
        }
    }

    // The areas the tests report, as a feature's own enum would.
    private enum TestProgressArea
    {
        #region Sync

        Sync = 10,
        SyncModList = 11,
        SyncCatalog = 12,
        SyncDownloads = 13,

        #endregion

        #region Installing

        Install = 20,
        Uninstall = 21,

        #endregion

        #region Checking

        VerifyInstalled = 30

        #endregion
    }

    // Another feature's areas, with a value equal to one of TestProgressArea's.
    private enum OtherProgressArea
    {
        #region Importing

        Import = 10

        #endregion
    }
}
