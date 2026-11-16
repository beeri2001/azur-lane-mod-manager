using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Connection;

/// <summary>
/// A check of the found Api (<see cref="ApiConnectionCheck"/>) started or ended; only a check that takes longer than its quiet period says so, so a card shows that it
///  checks only when the Api is slow to answer or gone.
/// </summary>
public sealed class ApiConnectionCheckChanged : AppEvent
{
    /// <summary>
    /// Whether a check runs now; false once it ended, after a loss it found was published.
    /// </summary>
    public bool IsChecking { get; }

    public ApiConnectionCheckChanged(bool isChecking)
    {
        IsChecking = isChecking;
    }
}
