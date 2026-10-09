namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// What the progress of <see cref="FakeProgressJobService"/> is about. Temporary, removed with the test-job button before
/// the redesign is merged.
/// </summary>
public enum FakeProgressKind
{
    #region Test jobs

    /// <summary>
    /// A made-up job that only counts steps, to try the progress window.
    /// </summary>
    TestJob = 10

    #endregion
}
