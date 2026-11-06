using AzurLaneModManager.Events.Tests.Support;

namespace AzurLaneModManager.Events.Tests;

public sealed class EventBusTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public void DeliversAnEventToItsSubscriber()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        int? receivedValue = null;
        using IDisposable subscription = eventBus.Subscribe<Ping>(ping => receivedValue = ping.Value);

        eventBus.Publish(new Ping(42));

        Assert.Equal(42, receivedValue);
    }

    [Fact]
    public void DeliversOnlyToSubscribersOfTheExactEventType()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        List<Ping> pingsReceived = [];
        List<Pong> pongsReceived = [];
        List<AppEvent> baseEventsReceived = [];
        using IDisposable pingSubscription = eventBus.Subscribe<Ping>(pingsReceived.Add);
        using IDisposable pongSubscription = eventBus.Subscribe<Pong>(pongsReceived.Add);
        using IDisposable baseSubscription = eventBus.Subscribe<AppEvent>(baseEventsReceived.Add);

        eventBus.Publish(new Ping(1));

        Assert.Single(pingsReceived);
        Assert.Empty(pongsReceived);
        Assert.Empty(baseEventsReceived);
    }

    [Fact]
    public void StopsDeliveringAfterTheSubscriptionIsDisposed()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        int receivedCount = 0;
        IDisposable subscription = eventBus.Subscribe<Ping>(_ => receivedCount++);

        eventBus.Publish(new Ping(1));
        subscription.Dispose();
        subscription.Dispose();
        eventBus.Publish(new Ping(2));

        Assert.Equal(1, receivedCount);
    }

    [Fact]
    public void ReportsAThrowingHandlerAndStillRunsTheNextOne()
    {
        List<Exception> failures = [];
        EventBus eventBus = new EventBus(null, failures.Add);
        InvalidOperationException thrown = new InvalidOperationException("boom");
        bool secondHandlerRan = false;
        using IDisposable throwingSubscription = eventBus.Subscribe<Ping>(_ => throw thrown);
        using IDisposable secondSubscription = eventBus.Subscribe<Ping>(_ => secondHandlerRan = true);

        Exception? caught = Record.Exception(() => eventBus.Publish(new Ping(1)));

        Assert.Null(caught);
        Assert.True(secondHandlerRan);
        Exception reportedFailure = Assert.Single(failures);
        Assert.Same(thrown, reportedFailure);
    }

    [Fact]
    public void AHandlerChangingSubscriptionsDuringPublishTakesEffectOnlyFromTheNextPublish()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        int newHandlerRunCount = 0;
        IDisposable? selfSubscription = null;
        selfSubscription = eventBus.Subscribe<Ping>(ReplaceItself);

        eventBus.Publish(new Ping(1));
        eventBus.Publish(new Ping(2));

        Assert.Equal(1, newHandlerRunCount);

        void ReplaceItself(Ping ping)
        {
            selfSubscription!.Dispose();
            eventBus.Subscribe<Ping>(_ => newHandlerRunCount++);
        }
    }

    [Fact]
    public async Task RunsAnOnMainThreadHandlerOnTheMainThread()
    {
        using FakeMainThread mainThread = new FakeMainThread();
        EventBus eventBus = new EventBus(mainThread.Post, _ => { });
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TaskCompletionSource<int> handlerThreadId =
            new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = eventBus.Subscribe<Ping>(RecordThread, EventDelivery.OnMainThread);

        await Task.Run(() => eventBus.Publish(new Ping(1)), cancellationToken);

        int threadId = await handlerThreadId.Task.WaitAsync(WaitTimeout, cancellationToken);
        Assert.Equal(mainThread.ManagedThreadId, threadId);

        void RecordThread(Ping ping) =>
            handlerThreadId.SetResult(Environment.CurrentManagedThreadId);
    }

    [Fact]
    public void RefusesOnMainThreadDeliveryWithoutAMainThreadButAllowsANormalSubscription()
    {
        EventBus eventBus = new EventBus(null, _ => { });

        Assert.Throws<InvalidOperationException>(() => eventBus.Subscribe<Ping>(_ => { }, EventDelivery.OnMainThread));

        bool received = false;
        using IDisposable subscription = eventBus.Subscribe<Ping>(_ => received = true);
        eventBus.Publish(new Ping(1));

        Assert.True(received);
    }

    [Fact]
    public async Task HandlesManyConcurrentSubscribersSafely()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        int totalReceived = 0;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        IEnumerable<Task> callerTasks =
            from callerIndex in Enumerable.Range(0, 200)
            select Task.Run(SubscribeAndPublish, cancellationToken);
        Task allCallers = Task.WhenAll(callerTasks);

        Exception? caught = await Record.ExceptionAsync(() => allCallers.WaitAsync(WaitTimeout, cancellationToken));

        Assert.Null(caught);

        int countBeforeFinalPublish = totalReceived;
        eventBus.Publish(new Ping(0));

        Assert.Equal(countBeforeFinalPublish, totalReceived);

        void SubscribeAndPublish()
        {
            using IDisposable subscription = eventBus.Subscribe<Ping>(_ => Interlocked.Increment(ref totalReceived));

            for (int publishIndex = 0; publishIndex < 50; publishIndex++)
                eventBus.Publish(new Ping(publishIndex));
        }
    }

    [Fact]
    public async Task PublishReturnsBeforeAnAsyncHandlerFinishes()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        TaskCompletionSource handlerGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource handlerFinished =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = eventBus.Subscribe<Ping>(WaitForTheGateAsync);

        eventBus.Publish(new Ping(1));

        Assert.False(handlerFinished.Task.IsCompleted);

        handlerGate.SetResult();
        await handlerFinished.Task.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);

        Assert.True(handlerFinished.Task.IsCompletedSuccessfully);

        async Task WaitForTheGateAsync(Ping ping)
        {
            await handlerGate.Task;
            handlerFinished.SetResult();
        }
    }

    [Fact]
    public async Task ReportsTheOriginalExceptionOfAFailingAsyncHandler()
    {
        TaskCompletionSource<Exception> failureReported =
            new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventBus eventBus = new EventBus(null, exception => failureReported.SetResult(exception));
        InvalidOperationException thrown = new InvalidOperationException("async boom");
        using IDisposable subscription = eventBus.Subscribe<Ping>(ThrowLaterAsync);

        eventBus.Publish(new Ping(1));

        Exception reported = await failureReported.Task.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        Assert.IsType<InvalidOperationException>(reported);
        Assert.Equal(thrown.Message, reported.Message);

        async Task ThrowLaterAsync(Ping ping)
        {
            await Task.Yield();
            throw thrown;
        }
    }

    [Fact]
    public async Task StartsAnAsyncOnMainThreadHandlerOnTheMainThread()
    {
        using FakeMainThread mainThread = new FakeMainThread();
        EventBus eventBus = new EventBus(mainThread.Post, _ => { });
        TaskCompletionSource<int> startedOnThreadId =
            new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = eventBus.Subscribe<Ping>(RecordThreadAsync, EventDelivery.OnMainThread);

        eventBus.Publish(new Ping(1));

        int threadId = await startedOnThreadId.Task.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);
        Assert.Equal(mainThread.ManagedThreadId, threadId);

        Task RecordThreadAsync(Ping ping)
        {
            startedOnThreadId.SetResult(Environment.CurrentManagedThreadId);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task PublishAsyncWaitsForEveryAsyncHandlerToFinish()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        TaskCompletionSource handlerGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool hasFinished = false;
        using IDisposable subscription = eventBus.Subscribe<Ping>(WaitForTheGateAsync);
        using IDisposable otherSubscription = eventBus.Subscribe<Ping>(_ => { });

        Task publishing = eventBus.PublishAsync(new Ping(1));
        bool wasDoneBeforeTheGate = publishing.IsCompleted;
        handlerGate.SetResult();
        await publishing.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);

        Assert.False(wasDoneBeforeTheGate);
        Assert.True(hasFinished);

        async Task WaitForTheGateAsync(Ping ping)
        {
            await handlerGate.Task;
            hasFinished = true;
        }
    }

    [Fact]
    public async Task PublishAsyncWaitsForAnOnMainThreadHandlerToFinish()
    {
        using FakeMainThread mainThread = new FakeMainThread();
        EventBus eventBus = new EventBus(mainThread.Post, _ => { });
        TaskCompletionSource handlerGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int? startedOnThreadId = null;
        bool hasFinished = false;
        using IDisposable subscription = eventBus.Subscribe<Ping>(RecordThreadAsync, EventDelivery.OnMainThread);

        Task publishing = eventBus.PublishAsync(new Ping(1));
        bool wasDoneBeforeTheGate = publishing.IsCompleted;
        handlerGate.SetResult();
        await publishing.WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);

        Assert.False(wasDoneBeforeTheGate);
        Assert.True(hasFinished);
        Assert.Equal(mainThread.ManagedThreadId, startedOnThreadId);

        async Task RecordThreadAsync(Ping ping)
        {
            startedOnThreadId = Environment.CurrentManagedThreadId;
            await handlerGate.Task;
            hasFinished = true;
        }
    }

    [Fact]
    public async Task PublishAsyncReportsFailingHandlersWithoutThrowingAndWaitsForTheOthers()
    {
        List<Exception> reported = [];
        EventBus eventBus = new EventBus(null, reported.Add);
        InvalidOperationException thrownRightAway = new InvalidOperationException("boom");
        InvalidOperationException thrownLater = new InvalidOperationException("async boom");
        bool hasOtherFinished = false;
        using IDisposable throwingSubscription = eventBus.Subscribe<Ping>(ping => throw thrownRightAway);
        using IDisposable failingSubscription = eventBus.Subscribe<Ping>(ThrowLaterAsync);
        using IDisposable otherSubscription = eventBus.Subscribe<Ping>(FinishLaterAsync);

        await eventBus.PublishAsync(new Ping(1)).WaitAsync(WaitTimeout, TestContext.Current.CancellationToken);

        Assert.True(hasOtherFinished);
        Assert.Equal(2, reported.Count);
        Assert.Contains(thrownRightAway, reported);
        Assert.Contains(thrownLater, reported);

        async Task ThrowLaterAsync(Ping ping)
        {
            await Task.Yield();
            throw thrownLater;
        }

        async Task FinishLaterAsync(Ping ping)
        {
            await Task.Yield();
            hasOtherFinished = true;
        }
    }

    private sealed class Ping : AppEvent
    {
        public Ping(int value)
        {
            Value = value;
        }

        public int Value { get; }
    }

    private sealed class Pong : AppEvent
    {
    }
}
