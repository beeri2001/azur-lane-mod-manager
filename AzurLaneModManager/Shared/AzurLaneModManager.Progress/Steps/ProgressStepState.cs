namespace AzurLaneModManager.Progress.Steps;

/// <summary>
/// How far along a <see cref="ProgressStep"/> is.
/// A step only moves forward, and one that failed counts as done: progress says how far along an operation is, not how its work ended.
/// </summary>
public enum ProgressStepState
{
    #region Not started

    /// <summary>
    /// The step is known but has not started yet.
    /// </summary>
    Planned = 10,

    #endregion

    #region Started

    /// <summary>
    /// The step is being worked on.
    /// </summary>
    InProgress = 20,

    #endregion

    #region Ended

    /// <summary>
    /// The step has ended, whether it succeeded or not.
    /// </summary>
    Done = 30

    #endregion
}
