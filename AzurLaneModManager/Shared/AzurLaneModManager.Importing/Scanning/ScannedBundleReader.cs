using System.Collections.Concurrent;
using System.Diagnostics;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Scanning;

/// <summary>
/// Reads every bundle of a scanned directory for the game path it names inside it, before the recognizers look at the directory: a bundle goes where it names, and
///  belongs to the skin its own name says, whatever the file is called (user, 2026-10-22).
/// A file of no known kind is read too, and is a bundle after all when it names a game path: some mods give their bundles an extension (".ys").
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
    /// The <paramref name="directories"/>, in their order, with every bundle under them read, reporting to <paramref name="progress"/> how many it has read of all
    ///  of them: now and then, and always once all are read.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    internal List<ScannedDirectory> ReadBundles(IReadOnlyList<ScannedDirectory> directories, IProgress<ImportPlanningProgress>? progress, CancellationToken cancellationToken)
    {
        List<string> bundlePaths = [];
        foreach (ScannedDirectory directory in directories)
            CollectBundlePaths(directory, bundlePaths);

        ReadingReporter reporter = new ReadingReporter(progress, bundlePaths.Count);
        ConcurrentDictionary<string, UnityBundleReading> readings = new ConcurrentDictionary<string, UnityBundleReading>(StringComparer.Ordinal);
        // Reading a bundle is mostly decompressing it, so one bundle per core keeps every core busy.
        ParallelOptions options = new ParallelOptions { CancellationToken = cancellationToken, MaxDegreeOfParallelism = Environment.ProcessorCount };

        Parallel.ForEach(bundlePaths, options, ReadBundle);

        IEnumerable<ScannedDirectory> readDirectoryQuery =
            from directory in directories
            select WithReadings(directory, readings);

        return readDirectoryQuery.ToList();

        void ReadBundle(string path)
        {
            readings[path] = _bundleReader.Read(path);
            reporter.CountRead();
        }
    }

    private static void CollectBundlePaths(ScannedDirectory directory, List<string> bundlePaths)
    {
        IEnumerable<string> pathQuery =
            from file in directory.Files
            where IsToBeRead(file)
            select file.Path;

        bundlePaths.AddRange(pathQuery);

        foreach (ScannedDirectory subdirectory in directory.Directories)
            CollectBundlePaths(subdirectory, bundlePaths);
    }

    private static bool IsToBeRead(ScannedFile file) =>
        file.Kind == FileKind.Bundle || (file.Kind == FileKind.Other && file.Length > 0);

    // The same tree in the same order, with every bundle's reading; a file of no known kind is a bundle only when it names a game path, and otherwise stays as it was.
    private static ScannedDirectory WithReadings(ScannedDirectory directory, IReadOnlyDictionary<string, UnityBundleReading> readings)
    {
        List<ScannedFile> files = [];
        foreach (ScannedFile file in directory.Files)
            files.Add(WithReading(file, readings));

        List<ScannedDirectory> subdirectories = [];
        foreach (ScannedDirectory subdirectory in directory.Directories)
            subdirectories.Add(WithReadings(subdirectory, readings));

        return new ScannedDirectory(directory.Path, directory.Name, subdirectories, files);
    }

    private static ScannedFile WithReading(ScannedFile file, IReadOnlyDictionary<string, UnityBundleReading> readings)
    {
        if (!IsToBeRead(file))
            return file;

        UnityBundleReading reading = readings[file.Path];
        if (file.Kind == FileKind.Bundle)
            return file.WithBundleReading(reading);

        ScannedFile bundle = new ScannedFile(file.Path, file.Name, FileKind.Bundle, file.Length, reading);
        return bundle.IsUsableBundle ? bundle : file;
    }

    /// <summary>
    /// Counts the bundles read and hands the count on now and then, and always once all are read.
    /// Bundles are read side by side, so counting and reporting go one at a time, which keeps the reported counts rising.
    /// </summary>
    private sealed class ReadingReporter
    {
        private readonly IProgress<ImportPlanningProgress>? _progress;
        private readonly int _bundleCount;
        private readonly Stopwatch _sinceLastReport = Stopwatch.StartNew();
        private readonly Lock _countLock = new Lock();

        private int _readBundleCount;

        internal ReadingReporter(IProgress<ImportPlanningProgress>? progress, int bundleCount)
        {
            _progress = progress;
            _bundleCount = bundleCount;

            Report();
        }

        internal void CountRead()
        {
            lock (_countLock)
            {
                _readBundleCount++;

                if (_readBundleCount == _bundleCount || _sinceLastReport.Elapsed >= ReportInterval)
                    Report();
            }
        }

        private void Report()
        {
            _progress?.Report(new ImportPlanningProgress(_readBundleCount, _bundleCount));
            _sinceLastReport.Restart();
        }
    }
}
