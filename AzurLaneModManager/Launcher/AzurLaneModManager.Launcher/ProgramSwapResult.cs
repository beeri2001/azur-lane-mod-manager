namespace AzurLaneModManager.Launcher;

/// <summary>
/// What a <see cref="ProgramSwapper"/> did.
/// </summary>
public enum ProgramSwapResult
{
    #region Nothing changed

    /// <summary>There was no swap to finish.</summary>
    NothingToFinish = 10,

    /// <summary>The update directory does not hold the new version of the program and its launcher.</summary>
    NewVersionMissing = 11,

    /// <summary>Another start of the launcher is swapping the program.</summary>
    SwapInProgress = 12,

    #endregion

    #region Swapped or undone

    /// <summary>The new version is in place.</summary>
    Swapped = 20,

    /// <summary>A file could not be moved, and the old version is back in place.</summary>
    RolledBack = 21,

    #endregion
}
