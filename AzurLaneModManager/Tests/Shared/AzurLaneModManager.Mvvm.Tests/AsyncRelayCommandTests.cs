using AzurLaneModManager.Mvvm.Tests.Support;

namespace AzurLaneModManager.Mvvm.Tests;

public sealed class AsyncRelayCommandTests
{
    [Fact]
    public async Task CannotRunAgainWhileItIsRunning()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        TaskCompletionSource actionGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int runCount = 0;
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", RunUntilReleasedAsync);

        command.Execute(null);
        Task firstRun = command.LastExecution;

        Assert.True(command.IsRunning);
        Assert.False(command.CanExecute(null));

        command.Execute(null);

        Assert.Equal(1, runCount);

        actionGate.SetResult();
        await firstRun.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.False(command.IsRunning);
        Assert.True(command.CanExecute(null));
        Assert.True(command.LastExecution.IsCompletedSuccessfully);

        async Task RunUntilReleasedAsync()
        {
            runCount++;
            await actionGate.Task;
        }
    }

    [Fact]
    public async Task ReportsAThrowingActionAndCanRunAgain()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        InvalidOperationException thrown = new InvalidOperationException("async boom");
        bool shouldThrow = true;
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", ThrowWhenAskedAsync);

        command.Execute(null);
        await command.LastExecution.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.True(command.LastExecution.IsCompletedSuccessfully);
        RecordingErrorReporter.ErrorReport report = Assert.Single(errorReporter.Reports);
        Assert.Same(thrown, report.Exception);
        Assert.Equal("Test command", report.What);
        Assert.True(command.CanExecute(null));

        shouldThrow = false;
        await command.ExecuteAsync(null);

        Assert.Single(errorReporter.Reports);

        async Task ThrowWhenAskedAsync()
        {
            await Task.Yield();
            if (shouldThrow)
                throw thrown;
        }
    }

    [Fact]
    public async Task AFailureTheHandlerHandlesIsNotReported()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        RecordingCommandFailureHandler failureHandler = new RecordingCommandFailureHandler { HandledType = typeof(TimeoutException) };
        TestViewModel viewModel = new TestViewModel(errorReporter, failureHandler);
        TimeoutException thrown = new TimeoutException("handled boom");
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.FromException(thrown));

        await command.ExecuteAsync(null);

        Assert.Same(thrown, Assert.Single(failureHandler.Failures));
        Assert.Empty(errorReporter.Reports);
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public async Task AFailureTheHandlerDoesNotHandleIsReported()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        RecordingCommandFailureHandler failureHandler = new RecordingCommandFailureHandler { HandledType = typeof(TimeoutException) };
        TestViewModel viewModel = new TestViewModel(errorReporter, failureHandler);
        InvalidOperationException thrown = new InvalidOperationException("unhandled boom");
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.FromException(thrown));

        await command.ExecuteAsync(null);

        Assert.Same(thrown, Assert.Single(failureHandler.Failures));
        RecordingErrorReporter.ErrorReport report = Assert.Single(errorReporter.Reports);
        Assert.Same(thrown, report.Exception);
        Assert.Equal("Test command", report.What);
    }

    [Fact]
    public async Task AFailingHandlerIsReportedTogetherWithTheFailureItWasGiven()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        InvalidOperationException handlerFailure = new InvalidOperationException("handler boom");
        RecordingCommandFailureHandler failureHandler = new RecordingCommandFailureHandler { OwnFailure = handlerFailure };
        TestViewModel viewModel = new TestViewModel(errorReporter, failureHandler);
        InvalidOperationException thrown = new InvalidOperationException("command boom");
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.FromException(thrown));

        await command.ExecuteAsync(null);

        Assert.Equal([handlerFailure, thrown], errorReporter.Reports.Select(report => report.Exception));
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public async Task AReportedFailureIsNotifiedAfterItIsReported()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        RecordingCommandFailureHandler failureHandler = new RecordingCommandFailureHandler();
        int reportCountWhenNotified = 0;
        failureHandler.WhenNotified = () => reportCountWhenNotified = errorReporter.Reports.Count;
        TestViewModel viewModel = new TestViewModel(errorReporter, failureHandler);
        InvalidOperationException thrown = new InvalidOperationException("reported boom");
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.FromException(thrown));

        await command.ExecuteAsync(null);

        Assert.Same(thrown, Assert.Single(failureHandler.NotifiedFailures));
        Assert.Equal(1, reportCountWhenNotified);
    }

    [Fact]
    public async Task ANotificationIsGivenTheCommandsName()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        RecordingCommandFailureHandler failureHandler = new RecordingCommandFailureHandler();
        TestViewModel viewModel = new TestViewModel(errorReporter, failureHandler);
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.FromException(new InvalidOperationException("named boom")));

        await command.ExecuteAsync(null);

        Assert.Equal("Test command", Assert.Single(failureHandler.NotifiedCommandNames));
    }

    [Fact]
    public async Task AFailureTheHandlerHandlesIsNotNotified()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        RecordingCommandFailureHandler failureHandler = new RecordingCommandFailureHandler { HandledType = typeof(TimeoutException) };
        TestViewModel viewModel = new TestViewModel(errorReporter, failureHandler);
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.FromException(new TimeoutException("handled boom")));

        await command.ExecuteAsync(null);

        Assert.Empty(failureHandler.NotifiedFailures);
    }

    [Fact]
    public async Task AFailingNotificationIsReportedAfterTheFailureItWasAbout()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        InvalidOperationException notifyFailure = new InvalidOperationException("notify boom");
        RecordingCommandFailureHandler failureHandler = new RecordingCommandFailureHandler { OwnNotifyFailure = notifyFailure };
        TestViewModel viewModel = new TestViewModel(errorReporter, failureHandler);
        InvalidOperationException thrown = new InvalidOperationException("command boom");
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.FromException(thrown));

        await command.ExecuteAsync(null);

        Assert.Equal([thrown, notifyFailure], errorReporter.Reports.Select(report => report.Exception));
        Assert.Equal(["Test command", "Telling the user about the failure of: Test command"], errorReporter.Reports.Select(report => report.What));
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public async Task RaisesCanExecuteChangedWhenItStartsAndEnds()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        AsyncRelayCommand command = viewModel.CreateAsyncCommand("Test command", () => Task.CompletedTask);
        int raisedCount = 0;
        command.CanExecuteChanged += (_, _) => raisedCount++;

        await command.ExecuteAsync(null);

        Assert.Equal(2, raisedCount);
    }

    [Fact]
    public async Task PassesATypedParameterThrough()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        int? received = null;
        AsyncRelayCommand command = viewModel.CreateAsyncCommand<int>("Test command", ReceiveAsync);

        await command.ExecuteAsync(42);

        Assert.Equal(42, received);

        Task ReceiveAsync(int value)
        {
            received = value;
            return Task.CompletedTask;
        }
    }
}
