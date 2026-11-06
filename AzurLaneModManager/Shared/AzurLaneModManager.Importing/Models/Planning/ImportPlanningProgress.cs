namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// How far the planner is with reading the bundles of what it plans, each to learn the game path it names.
/// </summary>
public sealed class ImportPlanningProgress
{
    /// <summary>
    /// How many of the <see cref="BundleCount"/> bundles are read so far.
    /// </summary>
    public int ReadBundleCount { get; }

    /// <summary>
    /// How many bundles (files without an extension) the chosen directory holds, at any depth; for a chosen file, 1 or 0.
    /// </summary>
    public int BundleCount { get; }

    public ImportPlanningProgress(int readBundleCount, int bundleCount)
    {
        ReadBundleCount = readBundleCount;
        BundleCount = bundleCount;
    }
}
