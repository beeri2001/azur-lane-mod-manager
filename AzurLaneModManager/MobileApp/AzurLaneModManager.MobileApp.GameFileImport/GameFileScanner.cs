using System.Security.Cryptography;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.Files;
using AzurLaneModManager.AzurLaneFiles.HashLists;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// Finds the modded files in the game that no library mod has, by comparing the whole AssetBundles tree with the game's hash lists: a file the lists do not name, or
///  name with another size, is not the game's own.
/// No file is read for that; a modded file of exactly the original size is not found.
/// First it runs the library's check (<see cref="ModInstaller.VerifyInstalledAsync"/>), which marks the library mods that are in the game; their files are left out,
///  and so are empty files.
/// Which of the files are new (not sent to the mod server before) is told from what the phone remembers it sent: the path, the size and the time it was last written;
///  a file whose time changed but not its size is read to compare its hash.
/// With them it collects the game's own layout files of the modded painting layers, which are sent with those as reference files (user, 2026-12-01): the files of
///  the painting directory that are no layer, have the base name of a modded layer, and are the game's own by the lists.
/// </summary>
public sealed class GameFileScanner
{
    private static readonly string AssetBundlesPath = $"{AzurLaneGamePaths.GameFilesPath}/{AzurLaneFileConstants.AssetBundlesDirectory}";
    private static readonly string PaintingPathPrefix = $"{AzurLaneFileConstants.AssetBundlesDirectory}/{AzurLaneFileConstants.BundleDirectories.Painting}/";

    private readonly IAzurLaneFileReader _fileReader;
    private readonly GameHashListReader _hashListReader;
    private readonly ModInstaller _modInstaller;
    private readonly SentGameFileStore _sentGameFileStore;
    private readonly IGameLauncher _gameLauncher;
    private readonly IProgressService _progressService;
    private readonly BundleNameParser _bundleNameParser;

    public GameFileScanner(
        IAzurLaneFileReader fileReader,
        GameHashListReader hashListReader,
        ModInstaller modInstaller,
        SentGameFileStore sentGameFileStore,
        IGameLauncher gameLauncher,
        IProgressService progressService,
        BundleNameParser bundleNameParser)
    {
        _fileReader = fileReader;
        _hashListReader = hashListReader;
        _modInstaller = modInstaller;
        _sentGameFileStore = sentGameFileStore;
        _gameLauncher = gameLauncher;
        _progressService = progressService;
        _bundleNameParser = bundleNameParser;
    }

    /// <summary>
    /// Scan the game's files.
    /// What stops the scan is said by the result's <see cref="GameFileScanResult.Outcome"/>; it never asks for Shizuku itself.
    /// </summary>
    public async Task<GameFileScanResult> ScanAsync(CancellationToken cancellationToken)
    {
        if (!_gameLauncher.IsInstalled)
            return GameFileScanResult.Factory.NotScanned(GameFileScanOutcome.GameNotInstalled);

        InstalledModsCheckResult checkResult = await _modInstaller.VerifyInstalledAsync(cancellationToken);
        if (checkResult == InstalledModsCheckResult.GameNotInstalled)
            return GameFileScanResult.Factory.NotScanned(GameFileScanOutcome.GameNotInstalled);

        if (checkResult == InstalledModsCheckResult.GameFilesUnreachable)
            return GameFileScanResult.Factory.NotScanned(GameFileScanOutcome.GameFilesUnreachable);

        using ProgressOperation operation = _progressService.StartOperation(GameFileImportProgressKind.Scan);
        try
        {
            return await ScanGameFilesAsync(operation, cancellationToken);
        }
        catch (AzurLaneFileNotFoundException)
        {
            return GameFileScanResult.Factory.NotScanned(GameFileScanOutcome.GameNeverStarted);
        }
        catch (AzurLaneFileAccessUnavailableException)
        {
            return GameFileScanResult.Factory.NotScanned(GameFileScanOutcome.GameFilesUnreachable);
        }
        catch (AzurLaneFileAccessException)
        {
            return GameFileScanResult.Factory.NotScanned(GameFileScanOutcome.ReadFailed);
        }
    }

    // The lists are read right after the listing: the game rewrites them when it starts, so both are of the same moment.
    private async Task<GameFileScanResult> ScanGameFilesAsync(ProgressOperation operation, CancellationToken cancellationToken)
    {
        ProgressStep listingStep = operation.AddStep();
        listingStep.Start();
        IReadOnlyList<AzurLaneFileEntry> entries = await _fileReader.ListFilesInTreeAsync(AssetBundlesPath, cancellationToken);
        GameHashList? hashList = await _hashListReader.ReadAsync(cancellationToken);
        IReadOnlySet<string> heldPaths = await _modInstaller.FindHeldTargetPathsAsync(cancellationToken);
        listingStep.Finish();

        if (hashList is null)
            return GameFileScanResult.Factory.NotScanned(GameFileScanOutcome.GameNeverStarted);

        List<UnknownGameFile> files = [];
        foreach (AzurLaneFileEntry entry in entries)
        {
            string targetPath = ToTargetPath(entry.FullPath);
            if (entry.Length == 0 || heldPaths.Contains(targetPath) || hashList.IsGameOwnSize(targetPath, entry.Length))
                continue;

            UnknownGameFileReason reason = hashList.IsListed(targetPath) ? UnknownGameFileReason.OtherSize : UnknownGameFileReason.NotListed;
            files.Add(new UnknownGameFile(targetPath, entry.Length, entry.LastWriteTime, reason));
        }

        IReadOnlySet<string> newPaths = await FindNewPathsAsync(files, operation, cancellationToken);
        IEnumerable<UnknownGameFile> newFileQuery =
            from file in files
            where newPaths.Contains(file.TargetPath)
            select file;

        return GameFileScanResult.Factory.Scanned(files, newFileQuery.ToList(), FindReferenceFiles(entries, files, hashList));
    }

    private List<ReferenceGameFile> FindReferenceFiles(IReadOnlyList<AzurLaneFileEntry> entries, IReadOnlyList<UnknownGameFile> files, GameHashList hashList)
    {
        IEnumerable<string> baseNameQuery =
            from file in files
            let name = GetPaintingFileName(file.TargetPath)
            where name is not null
            where _bundleNameParser.IsLayer(name)
            select _bundleNameParser.GetBaseName(name);

        HashSet<string> baseNames = baseNameQuery.ToHashSet(StringComparer.Ordinal);

        IEnumerable<ReferenceGameFile> referenceQuery =
            from entry in entries
            let targetPath = ToTargetPath(entry.FullPath)
            let name = GetPaintingFileName(targetPath)
            where name is not null
            where !_bundleNameParser.IsLayer(name)
            where baseNames.Contains(_bundleNameParser.GetBaseName(name))
            where hashList.IsGameOwnSize(targetPath, entry.Length)
            select new ReferenceGameFile(targetPath, entry.Length);

        return referenceQuery.ToList();
    }

    // The file's name when it is right in the painting directory; null for any other file.
    private static string? GetPaintingFileName(string targetPath) =>
        targetPath.StartsWith(PaintingPathPrefix, StringComparison.Ordinal) && targetPath.IndexOf('/', PaintingPathPrefix.Length) < 0
            ? targetPath[PaintingPathPrefix.Length..]
            : null;

    // A file is new unless it was sent with the same size and time; one whose time changed but not its size is read, and is not new when its hash is still the one
    //  that was sent (the record then takes the new time, so the file is not read again).
    private async Task<IReadOnlySet<string>> FindNewPathsAsync(IReadOnlyList<UnknownGameFile> files, ProgressOperation operation, CancellationToken cancellationToken)
    {
        IReadOnlyList<SentGameFile> sentFiles = await _sentGameFileStore.GetSentFilesAsync(cancellationToken);
        Dictionary<string, SentGameFile> sentFilesByPath = sentFiles.ToDictionary(file => file.TargetPath, StringComparer.Ordinal);

        HashSet<string> newPaths = new HashSet<string>(StringComparer.Ordinal);
        List<(UnknownGameFile File, SentGameFile Sent)> filesToRead = [];

        foreach (UnknownGameFile file in files)
        {
            if (!sentFilesByPath.TryGetValue(file.TargetPath, out SentGameFile? sent) || sent.ContentLength != file.Length)
                newPaths.Add(file.TargetPath);
            else if (sent.LastWriteTimeUtc != file.LastWriteTime.UtcDateTime)
                filesToRead.Add((file, sent));
        }

        IEnumerable<ProgressStep> stepQuery =
            from fileToRead in filesToRead
            select operation.AddStep(filePath: fileToRead.File.TargetPath);

        List<ProgressStep> steps = stepQuery.ToList();
        List<SentGameFile> unchangedFiles = [];

        foreach (((UnknownGameFile file, SentGameFile sent), ProgressStep step) in filesToRead.Zip(steps))
        {
            step.Start();

            string? hash = await HashIfThereAsync(file.TargetPath, cancellationToken);
            if (hash is not null && string.Equals(hash, sent.ContentHash, StringComparison.OrdinalIgnoreCase))
                unchangedFiles.Add(new SentGameFile { TargetPath = file.TargetPath, ContentLength = file.Length, LastWriteTimeUtc = file.LastWriteTime.UtcDateTime, ContentHash = sent.ContentHash });
            else if (hash is not null)
                newPaths.Add(file.TargetPath);

            step.Finish();
        }

        if (unchangedFiles.Count > 0)
            await _sentGameFileStore.SaveAsync(unchangedFiles, cancellationToken);

        return newPaths;
    }

    // None when the file went away since it was listed.
    private async Task<string?> HashIfThereAsync(string targetPath, CancellationToken cancellationToken)
    {
        try
        {
            await using Stream stream = await _fileReader.OpenReadAsync($"{AzurLaneGamePaths.GameFilesPath}/{targetPath}", cancellationToken);

            return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken));
        }
        catch (AzurLaneFileNotFoundException)
        {
            return null;
        }
    }

    private static string ToTargetPath(string gamePath) =>
        gamePath[(AzurLaneGamePaths.GameFilesPath.Length + 1)..];
}
