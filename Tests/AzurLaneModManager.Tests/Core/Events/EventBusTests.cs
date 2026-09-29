using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Core.Events;

public sealed class EventBusTests
{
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
        selfSubscription = eventBus.Subscribe<Ping>(_ =>
        {
            selfSubscription!.Dispose();
            eventBus.Subscribe<Ping>(_ => newHandlerRunCount++);
        });

        eventBus.Publish(new Ping(1));
        eventBus.Publish(new Ping(2));

        Assert.Equal(1, newHandlerRunCount);
    }

    [Fact]
    public async Task RunsAnOnMainThreadHandlerOnTheMainThread()
    {
        using FakeMainThread mainThread = new FakeMainThread();
        EventBus eventBus = new EventBus(mainThread.Post, _ => { });
        TaskCompletionSource<int> handlerRanOnThreadId = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = eventBus.Subscribe<Ping>(_ => handlerRanOnThreadId.SetResult(Environment.CurrentManagedThreadId), EventDelivery.OnMainThread);

        await Task.Run(() => eventBus.Publish(new Ping(1)), TestContext.Current.CancellationToken);

        int handlerThreadId = await handlerRanOnThreadId.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        Assert.Equal(mainThread.ManagedThreadId, handlerThreadId);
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
            select RunOneCallerAsync();

        Exception? caught = await Record.ExceptionAsync(() => Task.WhenAll(callerTasks).WaitAsync(TimeSpan.FromSeconds(30), cancellationToken));

        Assert.Null(caught);

        int countBeforeFinalPublish = totalReceived;
        eventBus.Publish(new Ping(0));

        Assert.Equal(countBeforeFinalPublish, totalReceived);

        Task RunOneCallerAsync() =>
            Task.Run(() =>
            {
                using IDisposable subscription = eventBus.Subscribe<Ping>(_ => Interlocked.Increment(ref totalReceived));

                for (int publishIndex = 0; publishIndex < 50; publishIndex++)
                    eventBus.Publish(new Ping(publishIndex));
            }, cancellationToken);
    }

    [Fact]
    public async Task PublishReturnsBeforeAnAsyncHandlerFinishes()
    {
        EventBus eventBus = new EventBus(null, _ => { });
        TaskCompletionSource handlerGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource handlerFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = eventBus.Subscribe<Ping>(async _ =>
        {
            await handlerGate.Task;
            handlerFinished.SetResult();
        });

        eventBus.Publish(new Ping(1));

        Assert.False(handlerFinished.Task.IsCompleted);

        handlerGate.SetResult();
        await handlerFinished.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.True(handlerFinished.Task.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task ReportsTheOriginalExceptionOfAFailingAsyncHandler()
    {
        TaskCompletionSource<Exception> failureReported = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventBus eventBus = new EventBus(null, exception => failureReported.SetResult(exception));
        InvalidOperationException thrown = new InvalidOperationException("async boom");
        using IDisposable subscription = eventBus.Subscribe<Ping>(async _ =>
        {
            await Task.Yield();
            throw thrown;
        });

        eventBus.Publish(new Ping(1));

        Exception reported = await failureReported.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        Assert.IsType<InvalidOperationException>(reported);
        Assert.Equal(thrown.Message, reported.Message);
    }

    [Fact]
    public async Task StartsAnAsyncOnMainThreadHandlerOnTheMainThread()
    {
        using FakeMainThread mainThread = new FakeMainThread();
        EventBus eventBus = new EventBus(mainThread.Post, _ => { });
        TaskCompletionSource<int> startedOnThreadId = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = eventBus.Subscribe<Ping>(_ =>
        {
            startedOnThreadId.SetResult(Environment.CurrentManagedThreadId);
            return Task.CompletedTask;
        }, EventDelivery.OnMainThread);

        eventBus.Publish(new Ping(1));

        int threadId = await startedOnThreadId.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        Assert.Equal(mainThread.ManagedThreadId, threadId);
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
