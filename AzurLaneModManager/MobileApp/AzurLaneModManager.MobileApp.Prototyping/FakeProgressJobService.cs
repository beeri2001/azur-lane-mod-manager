using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// Starts made-up jobs that report to the <see cref="IProgressService"/> like a real sync or install, to try the progress
/// window without a mod server or Shizuku. Each job has a random number of steps and takes 10 to 30 seconds. Temporary,
/// removed with the test-job button before the redesign is merged.
/// </summary>
public sealed class FakeProgressJobService
{
    private const int MinimumStepCount = 20;
    private const int MaximumStepCount = 60;
    private static readonly TimeSpan StepDuration = TimeSpan.FromMilliseconds(500);

    private readonly IProgressService _progressService;
    private readonly IErrorReporter _errorReporter;

    public FakeProgressJobService(IProgressService progressService, IErrorReporter errorReporter)
    {
        _progressService = progressService;
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Start one job in the background; it ends by itself.
    /// </summary>
    public void Start() =>
        Task.Run(RunJobAsync);

    private async Task RunJobAsync()
    {
        try
        {
            using ProgressOperation operation = _progressService.StartOperation(FakeProgressKind.TestJob);
            int stepCount = Random.Shared.Next(MinimumStepCount, MaximumStepCount + 1);
            IEnumerable<ProgressStep> stepQuery =
                from stepNumber in Enumerable.Range(1, stepCount)
                select operation.AddStep();

            List<ProgressStep> steps = stepQuery.ToList();

            foreach (ProgressStep step in steps)
            {
                step.Start();
                await Task.Delay(StepDuration);
                step.Finish();
            }
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Running a test progress job");
        }
    }
}
