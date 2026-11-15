using AzurLaneModManager.Events;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.Progress.Tests;

public sealed class ProgressServiceTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public void StartingAnOperationListsItAndPublishesAnEvent()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        Guid modId = Guid.NewGuid();

        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Install, modId);

        ProgressSnapshot? snapshot = recorder.ProgressService.GetOperation(operation.Id);
        Assert.NotNull(snapshot);
        Assert.Equal(operation.Id, snapshot.OperationId);
        Assert.Equal(TestProgressKind.Install, snapshot.Kind);
        Assert.Equal(modId, snapshot.ModId);
        Assert.Equal(0, snapshot.TotalCount);
        Assert.Empty(snapshot.Groups);
        Assert.Empty(snapshot.Steps);
        ProgressChanged progressChanged = Assert.Single(recorder.Events);
        Assert.Equal(operation.Id, progressChanged.OperationId);
        Assert.Equal(TestProgressKind.Install, progressChanged.Kind);
        Assert.False(progressChanged.HasEnded);
    }

    [Fact]
    public void CountsPlannedInProgressAndDoneSteps()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.VerifyInstalled);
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
    public void AStepSnapshotCarriesItsFileAndTheKindOfItsGroup()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Install);
        Guid modId = Guid.NewGuid();
        Guid conflictId = Guid.NewGuid();
        operation.AddGroup(TestProgressKind.Uninstall, conflictId).AddStep(conflictId, "AssetBundles/painting/old_tex");
        operation.AddStep(modId, "AssetBundles/painting/new_tex");
        operation.AddStep(modId);

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;

        ProgressStepSnapshot conflictStep = Assert.Single(Assert.Single(snapshot.Groups).Steps);
        Assert.Equal(TestProgressKind.Uninstall, conflictStep.GroupKind);
        Assert.Equal(conflictId, conflictStep.ModId);
        Assert.Equal("AssetBundles/painting/old_tex", conflictStep.FilePath);
        Assert.Equal(TestProgressKind.Install, snapshot.Steps[0].GroupKind);
        Assert.Equal("AssetBundles/painting/new_tex", snapshot.Steps[0].FilePath);
        Assert.Null(snapshot.Steps[1].FilePath);
    }

    [Fact]
    public void TheCurrentStepIsTheStepInProgressAlsoInANestedGroup()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        ProgressStep modListStep = operation.AddGroup(TestProgressKind.SyncModList).AddStep();
        ProgressGroup downloadsGroup = operation.AddGroup(TestProgressKind.SyncDownloads);
        Guid modId = Guid.NewGuid();
        ProgressStep firstDownload = downloadsGroup.AddStep(modId);
        ProgressStep secondDownload = downloadsGroup.AddStep();

        ProgressSnapshot beforeAnyStep = recorder.ProgressService.GetOperation(operation.Id)!;
        modListStep.Start();
        ProgressSnapshot duringModList = recorder.ProgressService.GetOperation(operation.Id)!;
        modListStep.Finish();
        ProgressSnapshot betweenSteps = recorder.ProgressService.GetOperation(operation.Id)!;
        firstDownload.Start();
        secondDownload.Start();
        ProgressSnapshot duringDownloads = recorder.ProgressService.GetOperation(operation.Id)!;

        Assert.Null(beforeAnyStep.CurrentStep);
        Assert.Equal(TestProgressKind.SyncModList, duringModList.CurrentStep?.GroupKind);
        Assert.Null(betweenSteps.CurrentStep);
        Assert.NotNull(duringDownloads.CurrentStep);
        Assert.Equal(TestProgressKind.SyncDownloads, duringDownloads.CurrentStep.GroupKind);
        Assert.Equal(modId, duringDownloads.CurrentStep.ModId);
        Assert.Same(duringDownloads.Groups[1].CurrentStep, duringDownloads.CurrentStep);
    }

    [Fact]
    public void TheGroupsOwnStepInProgressComesBeforeOneInANestedGroup()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Install);
        ProgressStep nestedStep = operation.AddGroup(TestProgressKind.Uninstall).AddStep();
        ProgressStep ownStep = operation.AddStep(filePath: "AssetBundles/painting/new_tex");
        nestedStep.Start();
        ownStep.Start();

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;

        Assert.Equal(TestProgressKind.Install, snapshot.CurrentStep?.GroupKind);
        Assert.Equal("AssetBundles/painting/new_tex", snapshot.CurrentStep?.FilePath);
    }

    [Fact]
    public void NestedGroupsCountsAddUpToTheParent()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        ProgressGroup modListGroup = operation.AddGroup(TestProgressKind.SyncModList);
        ProgressGroup downloadsGroup = operation.AddGroup(TestProgressKind.SyncDownloads);
        Guid modId = Guid.NewGuid();
        ProgressGroup modGroup = downloadsGroup.AddGroup(TestProgressKind.SyncDownloads, modId);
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
        Assert.Equal(TestProgressKind.SyncModList, modListSnapshot.Kind);
        Assert.Equal(operation.Id, modListSnapshot.OperationId);
        Assert.Equal(1, modListSnapshot.DoneCount);
        Assert.Equal(1, modListSnapshot.TotalCount);
        ProgressSnapshot downloadsSnapshot = snapshot.Groups[1];
        Assert.Equal(TestProgressKind.SyncDownloads, downloadsSnapshot.Kind);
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
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        operation.AddStep().Finish();

        ProgressSnapshot before = recorder.ProgressService.GetOperation(operation.Id)!;
        ProgressGroup downloadsGroup = operation.AddGroup(TestProgressKind.SyncDownloads);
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
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Install);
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
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Install);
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
        ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressKind.SyncCatalog);
        ProgressStep step = group.AddStep();
        step.Start();
        step.Finish();
        operation.Dispose();

        Assert.Equal(6, recorder.Events.Count);
        Assert.All(recorder.Events, progressChanged => Assert.Equal(operation.Id, progressChanged.OperationId));
        Assert.All(recorder.Events, progressChanged => Assert.Equal(TestProgressKind.Sync, progressChanged.Kind));
        Assert.Equal([false, false, false, false, false, true], recorder.Events.Select(progressChanged => progressChanged.HasEnded));
    }

    [Fact]
    public void EndingAnOperationRemovesItAndPublishesAnEndEventOnce()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Uninstall);

        operation.Dispose();
        operation.Dispose();

        Assert.Null(recorder.ProgressService.GetOperation(operation.Id));
        Assert.Empty(recorder.ProgressService.GetOperations());
        Assert.Equal(2, recorder.Events.Count);
        ProgressChanged endEvent = recorder.Events[1];
        Assert.Equal(operation.Id, endEvent.OperationId);
        Assert.Equal(TestProgressKind.Uninstall, endEvent.Kind);
        Assert.True(endEvent.HasEnded);
        Assert.False(recorder.Events[0].HasEnded);
        Assert.Null(recorder.Events[0].FinalSnapshot);
    }

    [Fact]
    public void TheEndEventCarriesTheOperationAsItEnded()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        ProgressGroup downloadsGroup = operation.AddGroup(TestProgressKind.SyncDownloads);
        downloadsGroup.AddStep().Finish();
        ProgressStep lastStep = downloadsGroup.AddStep();
        downloadsGroup.AddStep();
        lastStep.Finish();

        operation.Dispose();

        ProgressChanged endEvent = recorder.Events[^1];
        Assert.True(endEvent.HasEnded);
        Assert.NotNull(endEvent.FinalSnapshot);
        Assert.Equal(operation.Id, endEvent.FinalSnapshot.OperationId);
        Assert.Equal(TestProgressKind.Sync, endEvent.FinalSnapshot.Kind);
        Assert.Equal(2, endEvent.FinalSnapshot.DoneCount);
        Assert.Equal(3, endEvent.FinalSnapshot.TotalCount);
        Assert.Equal(TestProgressKind.SyncDownloads, Assert.Single(endEvent.FinalSnapshot.Groups).Kind);
    }

    [Fact]
    public void CallsAfterTheOperationEndedAreIgnoredWithoutEvents()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressKind.SyncDownloads);
        ProgressStep plannedStep = group.AddStep();
        ProgressStep startedStep = group.AddStep();
        startedStep.Start();
        operation.Dispose();
        int eventCountAfterEnd = recorder.Events.Count;

        plannedStep.Start();
        startedStep.Finish();
        ProgressGroup lateGroup = group.AddGroup(TestProgressKind.SyncCatalog);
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
        using ProgressOperation firstOperation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        using ProgressOperation secondOperation = recorder.ProgressService.StartOperation(TestProgressKind.Install, Guid.NewGuid());
        using ProgressOperation thirdOperation = recorder.ProgressService.StartOperation(TestProgressKind.VerifyInstalled);
        secondOperation.Dispose();
        using ProgressOperation fourthOperation = recorder.ProgressService.StartOperation(TestProgressKind.Uninstall, Guid.NewGuid());

        IReadOnlyList<ProgressSnapshot> snapshots = recorder.ProgressService.GetOperations();

        Assert.Equal(
            [firstOperation.Id, thirdOperation.Id, fourthOperation.Id],
            snapshots.Select(snapshot => snapshot.OperationId));
        Assert.Equal(
            [TestProgressKind.Sync, TestProgressKind.VerifyInstalled, TestProgressKind.Uninstall],
            snapshots.Select(snapshot => snapshot.Kind));
    }

    [Fact]
    public void GetOperationOfAnUnknownIdIsNull()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);

        Assert.Null(recorder.ProgressService.GetOperation(Guid.NewGuid()));
    }

    [Fact]
    public void ASnapshotDoesNotChangeAfterwards()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressKind.SyncDownloads);
        ProgressStep step = group.AddStep();

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;
        step.Finish();
        group.AddStep();
        operation.AddGroup(TestProgressKind.SyncCatalog);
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
    public void KindsOfDifferentEnumTypesWithTheSameValueAreToldApart()
    {
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation testOperation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        using ProgressOperation otherOperation = recorder.ProgressService.StartOperation(OtherProgressKind.Import);
        ProgressGroup otherGroup = testOperation.AddGroup(OtherProgressKind.Import);

        ProgressSnapshot testSnapshot = recorder.ProgressService.GetOperation(testOperation.Id)!;
        ProgressSnapshot otherSnapshot = recorder.ProgressService.GetOperation(otherOperation.Id)!;

        Assert.Equal((int)TestProgressKind.Sync, (int)OtherProgressKind.Import);
        Assert.Equal(TestProgressKind.Sync, testSnapshot.Kind);
        Assert.Equal(OtherProgressKind.Import, otherSnapshot.Kind);
        Assert.NotEqual(testSnapshot.Kind, otherSnapshot.Kind);
        ProgressSnapshot groupSnapshot = Assert.Single(testSnapshot.Groups);
        Assert.Equal(OtherProgressKind.Import, groupSnapshot.Kind);
        Assert.Equal(otherGroup.Kind, groupSnapshot.Kind);
        IReadOnlyList<ProgressChanged> events = recorder.Events;
        Assert.Equal(TestProgressKind.Sync, events[0].Kind);
        Assert.Equal(OtherProgressKind.Import, events[1].Kind);
        Assert.NotEqual(events[0].Kind, events[1].Kind);
    }

    [Fact]
    public async Task ConcurrentStepsFromManyThreadsGiveExactCounts()
    {
        const int threadCount = 8;
        const int stepsPerThread = 500;
        using ProgressEventRecorder recorder = new ProgressEventRecorder();
        using ProgressOperation operation = recorder.ProgressService.StartOperation(TestProgressKind.Sync);
        ProgressGroup group = operation.AddGroup(TestProgressKind.SyncDownloads);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TaskCompletionSource startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IEnumerable<Task> workerQuery =
            from threadIndex in Enumerable.Range(0, threadCount)
            select Task.Run(WorkAsync, cancellationToken);
        List<Task> workers = workerQuery.ToList();

        startGate.SetResult();
        await Task.WhenAll(workers).WaitAsync(WaitTimeout, cancellationToken);

        ProgressSnapshot snapshot = recorder.ProgressService.GetOperation(operation.Id)!;
        Assert.Equal(threadCount * stepsPerThread, snapshot.TotalCount);
        Assert.Equal(threadCount * stepsPerThread, snapshot.DoneCount);
        Assert.Equal(0, snapshot.InProgressCount);
        Assert.Equal(0, snapshot.PlannedCount);
        // The start, the group, and per step its adding, starting and finishing.
        Assert.Equal(2 + 3 * threadCount * stepsPerThread, recorder.Events.Count);

        async Task WorkAsync()
        {
            await startGate.Task;
            for (int stepIndex = 0; stepIndex < stepsPerThread; stepIndex++)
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

    // The kinds the tests report, as a feature's own enum would.
    private enum TestProgressKind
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

    // Another feature's kinds, with a value equal to one of TestProgressKind's.
    private enum OtherProgressKind
    {
        #region Importing

        Import = 10

        #endregion
    }
}
