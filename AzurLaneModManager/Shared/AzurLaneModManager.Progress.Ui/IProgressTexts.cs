using AzurLaneModManager.Progress.Snapshots;

namespace AzurLaneModManager.Progress.Ui;

/// <summary>
/// The texts the progress window shows for a job.
/// Each app creates them, since only the app knows the kinds of jobs its features report.
/// </summary>
public interface IProgressTexts
{
    /// <summary>
    /// What the job does, as its title in the progress window ("Syncing the library").
    /// </summary>
    /// <param name="operation">The job, as the progress service reports it.</param>
    string DescribeOperation(ProgressSnapshot operation);

    /// <summary>
    /// How far the job is, in words that fit it ("92 of 218 files"), or null when only its bar shows.
    /// </summary>
    /// <param name="operation">The job, as the progress service reports it.</param>
    string? DescribeCount(ProgressSnapshot operation);

    /// <summary>
    /// What the job works on right now ("Downloading Belfast · Maid"), from its <see cref="ProgressSnapshot.CurrentStep"/>; null when there is nothing to say, for
    ///  example between two steps.
    /// </summary>
    /// <param name="operation">The job, as the progress service reports it.</param>
    string? DescribeDetail(ProgressSnapshot operation);
}
