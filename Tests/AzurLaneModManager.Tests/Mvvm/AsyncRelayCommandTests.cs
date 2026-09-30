using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Mvvm;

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
