using AzurLaneModManager.Mvvm.Tests.Support;

namespace AzurLaneModManager.Mvvm.Tests;

public sealed class InlineValueEntryTests
{
    private const string ActionName = "Enter value";

    [Fact]
    public void OpensWithTheCurrentValue()
    {
        InlineValueEntry entry = CreateEntry(() => "5", _ => Task.FromResult<string?>(null));

        entry.OpenCommand.Execute(null);

        Assert.True(entry.IsOpen);
        Assert.Equal("5", entry.Text);
        Assert.False(entry.HasWarning);
    }

    [Fact]
    public void OpeningAnOpenEntryKeepsWhatWasTyped()
    {
        string currentValue = "5";
        InlineValueEntry entry = CreateEntry(() => currentValue, _ => Task.FromResult<string?>(null));
        entry.OpenCommand.Execute(null);
        entry.Text = "12";
        currentValue = "7";

        entry.OpenCommand.Execute(null);

        Assert.True(entry.IsOpen);
        Assert.Equal("12", entry.Text);
    }

    [Fact]
    public async Task TakingAValueClosesTheEntry()
    {
        List<string> taken = [];
        InlineValueEntry entry = CreateEntry(() => "5", TakeAsync);
        entry.OpenCommand.Execute(null);
        entry.Text = "12";

        await entry.TakeCommand.ExecuteAsync(null);

        Assert.Equal(["12"], taken);
        Assert.False(entry.IsOpen);
        Assert.False(entry.HasWarning);

        Task<string?> TakeAsync(string text)
        {
            taken.Add(text);
            return Task.FromResult<string?>(null);
        }
    }

    [Fact]
    public async Task AValueThatIsNotTakenKeepsTheEntryOpenWithTheWarning()
    {
        InlineValueEntry entry = CreateEntry(() => "5", _ => Task.FromResult<string?>("Not a number"));
        entry.OpenCommand.Execute(null);
        entry.Text = "twelve";

        await entry.TakeCommand.ExecuteAsync(null);

        Assert.True(entry.IsOpen);
        Assert.Equal("twelve", entry.Text);
        Assert.True(entry.HasWarning);
        Assert.Equal("Not a number", entry.Warning);
    }

    [Fact]
    public async Task TakingAgainClearsTheWarningWhileItRuns()
    {
        TaskCompletionSource<string?> secondTake = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        int takeCount = 0;
        InlineValueEntry entry = CreateEntry(() => "5", TakeAsync);
        entry.OpenCommand.Execute(null);
        await entry.TakeCommand.ExecuteAsync(null);
        Assert.True(entry.HasWarning);

        entry.TakeCommand.Execute(null);
        Task running = entry.TakeCommand.LastExecution;

        Assert.False(entry.HasWarning);
        Assert.Equal(string.Empty, entry.Warning);

        secondTake.SetResult(null);
        await running.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.False(entry.IsOpen);

        Task<string?> TakeAsync(string text)
        {
            takeCount++;
            return takeCount == 1 ? Task.FromResult<string?>("Not a number") : secondTake.Task;
        }
    }

    [Fact]
    public async Task CannotBeCancelledWhileTheValueIsTaken()
    {
        TaskCompletionSource<string?> take = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        InlineValueEntry entry = CreateEntry(() => "5", _ => take.Task);
        entry.OpenCommand.Execute(null);

        entry.TakeCommand.Execute(null);
        Task running = entry.TakeCommand.LastExecution;

        Assert.True(entry.IsTaking);
        Assert.False(entry.CancelCommand.CanExecute(null));
        entry.CancelCommand.Execute(null);
        Assert.True(entry.IsOpen);

        take.SetResult("Could not connect");
        await running.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.False(entry.IsTaking);
        Assert.True(entry.CancelCommand.CanExecute(null));
        Assert.True(entry.IsOpen);
        Assert.Equal("Could not connect", entry.Warning);
    }

    [Fact]
    public async Task CancellingClosesTheEntryAndForgetsWhatWasTyped()
    {
        string currentValue = "5";
        InlineValueEntry entry = CreateEntry(() => currentValue, _ => Task.FromResult<string?>("Not a number"));
        entry.OpenCommand.Execute(null);
        entry.Text = "twelve";
        await entry.TakeCommand.ExecuteAsync(null);

        entry.CancelCommand.Execute(null);

        Assert.False(entry.IsOpen);
        Assert.False(entry.HasWarning);

        currentValue = "7";
        entry.OpenCommand.Execute(null);

        Assert.Equal("7", entry.Text);
        Assert.False(entry.HasWarning);
    }

    [Fact]
    public async Task TakesNothingWhileClosed()
    {
        int takeCount = 0;
        InlineValueEntry entry = CreateEntry(() => "5", TakeAsync);

        await entry.TakeCommand.ExecuteAsync(null);

        Assert.Equal(0, takeCount);
        Assert.False(entry.IsOpen);

        Task<string?> TakeAsync(string text)
        {
            takeCount++;
            return Task.FromResult<string?>(null);
        }
    }

    private static InlineValueEntry CreateEntry(Func<string> readValue, Func<string, Task<string?>> takeAsync) =>
        new InlineValueEntry(ActionName, readValue, takeAsync, new RecordingErrorReporter(), new RecordingCommandFailureHandler());
}
