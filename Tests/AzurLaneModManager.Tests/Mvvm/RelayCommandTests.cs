using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Mvvm;

public sealed class RelayCommandTests
{
    [Fact]
    public void RunsItsAction()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        bool ran = false;
        RelayCommand command = viewModel.CreateCommand("Test command", () => ran = true);

        command.Execute(null);

        Assert.True(ran);
        Assert.Empty(errorReporter.Reports);
    }

    [Fact]
    public void ReportsAThrowingActionInsteadOfThrowing()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        InvalidOperationException thrown = new InvalidOperationException("boom");
        RelayCommand command = viewModel.CreateCommand("Test command", () => throw thrown);

        Exception? caught = Record.Exception(() => command.Execute(null));

        Assert.Null(caught);
        RecordingErrorReporter.ErrorReport report = Assert.Single(errorReporter.Reports);
        Assert.Same(thrown, report.Exception);
        Assert.Equal("Test command", report.What);
    }

    [Fact]
    public void ExecutesOnlyWhenItCanExecute()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        bool canExecute = false;
        bool ran = false;
        RelayCommand command = viewModel.CreateCommand("Test command", () => ran = true, () => canExecute);

        command.Execute(null);

        Assert.False(ran);
        Assert.False(command.CanExecute(null));

        canExecute = true;

        Assert.True(command.CanExecute(null));

        command.Execute(null);

        Assert.True(ran);
    }

    [Fact]
    public void RaisesCanExecuteChangedOnce()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        RelayCommand command = viewModel.CreateCommand("Test command", () => { });
        int raisedCount = 0;
        command.CanExecuteChanged += (_, _) => raisedCount++;

        command.RaiseCanExecuteChanged();

        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public void PassesATypedParameterThrough()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        string? received = null;
        RelayCommand command = viewModel.CreateCommand<string>("Test command", parameter => received = parameter);

        command.Execute("hello");

        Assert.Equal("hello", received);
    }
}
