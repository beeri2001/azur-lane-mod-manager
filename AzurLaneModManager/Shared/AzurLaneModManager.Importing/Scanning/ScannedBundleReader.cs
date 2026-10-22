using System.Diagnostics;
using AzurLaneModManager.Bundles;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Scanning;

/// <summary>
/// Reads every bundle of a scanned directory for the game path it names inside it, before the recognizers look at the
/// directory: a bundle goes where it names, and belongs to the skin its own name says, whatever the file is called
/// (user, 2026-10-22).
/// </summary>
internal sealed class ScannedBundleReader
{
    // Often enough for a count on screen to keep moving, seldom enough not to flood it.
    private static readonly TimeSpan ReportInterval = TimeSpan.FromMilliseconds(100);

    private readonly UnityBundleIdentityReader _bundleReader;

    internal ScannedBundleReader(UnityBundleIdentityReader bundleReader)
    {
        _bundleReader = bundleReader;
    }

    /// <summary>
    /// The <paramref name="directory"/> with every bundle under it read, reporting to <paramref name="progress"/> how many
    /// it has read: now and then, and always once all are read.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    internal ScannedDirectory ReadBundles(ScannedDirectory directory, IProgress<ImportPlanningProgress>? progress, CancellationToken cancellationToken)
    {
        ReadingReporter reporter = new ReadingReporter(progress, CountBundles(directory));
        return ReadBundles(directory, reporter, cancellationToken);
    }

    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    private ScannedDirectory ReadBundles(ScannedDirectory directory, ReadingReporter reporter, CancellationToken cancellationToken)
    {
        List<ScannedFile> files = [];
        foreach (ScannedFile file in directory.Files)
        {
            if (file.Kind != FileKind.Bundle)
            {
                files.Add(file);
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            files.Add(file.WithBundleReading(_bundleReader.Read(file.Path)));
            reporter.CountRead();
        }

        List<ScannedDirectory> subdirectories = [];
        foreach (ScannedDirectory subdirectory in directory.Directories)
            subdirectories.Add(ReadBundles(subdirectory, reporter, cancellationToken));

        return new ScannedDirectory(directory.Path, directory.Name, subdirectories, files);
    }

    private static int CountBundles(ScannedDirectory directory) =>
        directory.Files.Count(file => file.Kind == FileKind.Bundle) + directory.Directories.Sum(CountBundles);

    /// <summary>
    /// Counts the bundles read and hands the count on now and then, and always once all are read.
    /// </summary>
    private sealed class ReadingReporter
    {
        private readonly IProgress<ImportPlanningProgress>? _progress;
        private readonly int _bundleCount;
        private readonly Stopwatch _sinceLastReport = Stopwatch.StartNew();

        private int _readBundleCount;

        internal ReadingReporter(IProgress<ImportPlanningProgress>? progress, int bundleCount)
        {
            _progress = progress;
            _bundleCount = bundleCount;

            Report();
        }

        internal void CountRead()
        {
            _readBundleCount++;

            if (_readBundleCount == _bundleCount || _sinceLastReport.Elapsed >= ReportInterval)
                Report();
        }

        private void Report()
        {
            _progress?.Report(new ImportPlanningProgress(_readBundleCount, _bundleCount));
            _sinceLastReport.Restart();
        }
    }
}
