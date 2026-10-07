using AzurLaneModManager.Mvvm.Tests.Support;

namespace AzurLaneModManager.Mvvm.Tests;

public sealed class ObservableObjectTests
{
    [Fact]
    public void RaisesPropertyChangedOnlyWhenTheValueActuallyChanges()
    {
        RecordingErrorReporter errorReporter = new RecordingErrorReporter();
        TestViewModel viewModel = new TestViewModel(errorReporter);
        List<string?> changedProperties = [];
        viewModel.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

        viewModel.Text = "same";
        viewModel.Text = "same";

        string firstChange = Assert.Single(changedProperties)!;
        Assert.Equal(nameof(TestViewModel.Text), firstChange);

        viewModel.Text = "different";

        Assert.Equal(2, changedProperties.Count);
        Assert.Equal(nameof(TestViewModel.Text), changedProperties[1]);
    }
}
