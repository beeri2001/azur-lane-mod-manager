using System.Collections.Concurrent;
using AzurLaneModManager.AzurLaneFiles.Files;
using AzurLaneModManager.AzurLaneFiles.Processes;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.HashLists;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress.Steps;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// Puts a synced mod into the game and takes it out again.
/// A mod is installed by writing each of its files from the phone's own copy to its game path and checking the hash of what is there; it is removed by deleting
///  them, which the game answers by downloading its own file again.
/// What is installed is recorded in the mod's install state, which only the phone decides.
/// Two mods' files never overlap by definition of "conflict" below, so their installs/removals can run at the same time; only operations that touch the *same* mod
///  are ever serialized against each other.
/// </summary>
public sealed class ModInstaller
{
    private static readonly TimeSpan ExclusiveEnterTimeout = TimeSpan.FromSeconds(5);

    // Each group's check has its game files hashed where they are; half the processors leaves the other half for the library, which stays open and scrolls meanwhile.
    private static readonly int GroupsCheckedAtOnce = Math.Max(1, Environment.ProcessorCount / 2);

    // The most mods the check hashes together: a large library needs few hash commands, each of which takes a while to start, and its progress still moves meanwhile.
    private const int MostModsHashedTogether = 20;

    private static readonly IReadOnlyDictionary<string, string> NoHashes = new Dictionary<string, string>();

    private readonly IAzurLaneFileReader _fileReader;
    private readonly IAzurLaneFileWriter _fileWriter;
    private readonly GameHashListReader _hashListReader;
    private readonly ModCatalogStore _modCatalogStore;
    private readonly LocalModStorage _localModStorage;
    private readonly IGameLauncher _gameLauncher;
    private readonly IAzurLaneGameProcessChecker _gameProcessChecker;
    private readonly IEventBus _eventBus;
    private readonly IProgressService _progressService;
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _modGates = [];
    // What is being done to each mod right now; a mod with nothing going on is not in it.
    private readonly ConcurrentDictionary<Guid, ModInstallActivity> _activities = [];
    private readonly Lock _checkLock = new Lock();
    private Task<InstalledModsCheckResult>? _runningCheck;

    public ModInstaller(IAzurLaneFileReader fileReader, IAzurLaneFileWriter fileWriter, GameHashListReader hashListReader, ModCatalogStore modCatalogStore, LocalModStorage localModStorage, IGameLauncher gameLauncher, IAzurLaneGameProcessChecker gameProcessChecker, IEventBus eventBus, IProgressService progressService)
    {
        _fileReader = fileReader;
        _fileWriter = fileWriter;
        _hashListReader = hashListReader;
        _modCatalogStore = modCatalogStore;
        _localModStorage = localModStorage;
        _gameLauncher = gameLauncher;
        _gameProcessChecker = gameProcessChecker;
        _eventBus = eventBus;
        _progressService = progressService;

        eventBus.Subscribe<ModCatalogChanged>(ForgetRemovedMods);
    }

    /// <summary>
    /// The mods whose files may be in the game (installed, broken, or being installed or uninstalled right now) that replace a game file this mod replaces too.
    /// Installing the mod takes these out.
    /// An installed mod is compared by the files its install wrote, which an edit since does not change.
    /// </summary>
    public async Task<IReadOnlyList<Mod>> FindConflictsAsync(Mod mod, CancellationToken cancellationToken = default)
    {
        IEnumerable<string> pathQuery =
            from file in mod.Files
            select file.TargetPath;

        HashSet<string> paths = pathQuery.ToHashSet();
        IReadOnlyList<Mod> mods = await _modCatalogStore.GetModsAsync(cancellationToken);

        IEnumerable<Mod> query =
            from other in mods
            where other.Id != mod.Id
            where MayHaveGameFiles(other)
            where GetFilesInGame(other).Any(file => paths.Contains(file.TargetPath))
            select other;

        return query.ToList();
    }

    /// <summary>
    /// The target paths the library mods may have files at in the game: those of every mod that is installed, a broken install, or being installed or uninstalled.
    /// A modded file at one of these paths is a library mod's, not one the app knows nothing about.
    /// </summary>
    public async Task<IReadOnlySet<string>> FindHeldTargetPathsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Mod> mods = await _modCatalogStore.GetModsAsync(cancellationToken);
        IEnumerable<string> query =
            from mod in mods
            where MayHaveGameFiles(mod)
            from file in GetFilesInGame(mod)
            select file.TargetPath;

        return query.ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// The modded game files this mod would overwrite that no library mod has: copied into the game by hand or with another tool.
    /// Uninstalling the mod later deletes them, so the modded file is lost; the install asks first (see <see cref="InstallAsync"/>).
    /// A file at one of the mod's paths counts when the game's hash lists do not name it, or name it with another size.
    /// A path no file is at is no problem, and neither is a path a mod that may have game files holds (this mod too): those are <see cref="FindConflictsAsync"/>'s.
    /// Without hash lists (the game was never started), no file counts.
    /// Returns the target paths, in the mod's order.
    /// </summary>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The game's files cannot be reached (Shizuku is not running or has not allowed the app).</exception>
    /// <exception cref="ModInstallFailedException">The game's files or hash lists could not be read for another reason.</exception>
    public Task<IReadOnlyList<string>> FindUnknownModdedFilesAsync(Mod mod, CancellationToken cancellationToken = default) =>
        CompareWithHashListAsync(mod, ReadHashListLazily(cancellationToken), cancellationToken);

    // What FindUnknownModdedFilesAsync does, with hash lists that are only read once a file needs them, and then kept for the other mods of a group.
    private async Task<IReadOnlyList<string>> CompareWithHashListAsync(Mod mod, Lazy<Task<GameHashList?>> lazyHashList, CancellationToken cancellationToken)
    {
        IReadOnlySet<string> heldPaths = await FindHeldTargetPathsAsync(cancellationToken);

        IEnumerable<string> pathQuery =
            from file in mod.Files
            where !heldPaths.Contains(file.TargetPath)
            select file.TargetPath;

        List<string> paths = pathQuery.ToList();

        try
        {
            IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles = await ListDirectoriesOfAsync(paths, cancellationToken);
            IEnumerable<string> presentPathQuery =
                from path in paths
                where gameFiles.ContainsKey(GetGamePath(path))
                select path;

            List<string> presentPaths = presentPathQuery.ToList();
            if (presentPaths.Count == 0)
                return [];

            GameHashList? hashList = await lazyHashList.Value;
            if (hashList is null)
                return [];

            IEnumerable<string> unknownPathQuery =
                from path in presentPaths
                where !hashList.IsGameOwnSize(path, gameFiles[GetGamePath(path)].Length)
                select path;

            return unknownPathQuery.ToList();
        }
        catch (AzurLaneFileAccessException exception) when (exception is not AzurLaneFileAccessUnavailableException)
        {
            throw new ModInstallFailedException(mod, exception);
        }
    }

    /// <summary>
    /// Install a mod.
    /// What is in the way is replaced when <paramref name="replacement"/> allows it: mods that replace one of the same game files are taken out first, and modded game
    ///  files no library mod has (<see cref="FindUnknownModdedFilesAsync"/>) are overwritten.
    /// A failed install deletes what it wrote.
    /// </summary>
    /// <exception cref="RequiresAzurLaneInstalledException">Azur Lane is not installed.</exception>
    /// <exception cref="RequiresAzurLaneClosedException">Azur Lane is running.</exception>
    /// <exception cref="ModConflictException">A mod that overlaps, or a modded game file no library mod has, was not allowed to be replaced.</exception>
    /// <exception cref="ModNotFullySyncedException">A file of the mod is not completely on the phone.</exception>
    /// <exception cref="ModBusyException">
    /// This mod (or one it would replace) is already being installed or uninstalled, or another mod got in the way while this install waited for its turn.
    /// </exception>
    /// <exception cref="ModInstallFailedException">Whether Azur Lane is running could not be checked, or writing to the game failed.</exception>
    /// <exception cref="ModUninstallFailedException">A conflicting mod could not be uninstalled to make room for this one.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">
    /// The game's files cannot be reached (Shizuku is not running or has not allowed the app), before or during the install.
    /// What was written is deleted again where possible, as with any failed install.
    /// </exception>
    public Task InstallAsync(Mod mod, ModInstallReplacement replacement, CancellationToken cancellationToken = default) =>
        RunInstallAsync(mod, replacement, ReadHashListLazily(cancellationToken), reportsProgress: true, cancellationToken);

    /// <summary>
    /// Install a mod as <see cref="InstallAsync"/> does, as one step of a larger progress operation (<see cref="ModGroupInstaller"/>): it starts none of its own.
    /// The group's installs share <paramref name="lazyHashList"/> (<see cref="ReadHashListLazily"/>), as the game does not run, and so does not change it, meanwhile.
    /// </summary>
    internal Task InstallAsStepAsync(Mod mod, ModInstallReplacement replacement, Lazy<Task<GameHashList?>> lazyHashList, CancellationToken cancellationToken) =>
        RunInstallAsync(mod, replacement, lazyHashList, reportsProgress: false, cancellationToken);

    /// <summary>
    /// The game's hash lists, read the first time something asks for them, and only then; null in it when the game has none.
    /// </summary>
    internal Lazy<Task<GameHashList?>> ReadHashListLazily(CancellationToken cancellationToken) =>
        new Lazy<Task<GameHashList?>>(() => ReadHashListOrNoneAsync(cancellationToken));

    /// <summary>
    /// Remove a mod: delete its files from the game.
    /// A failure leaves the mod as a broken install, and can be repeated.
    /// </summary>
    /// <exception cref="RequiresAzurLaneInstalledException">Azur Lane is not installed.</exception>
    /// <exception cref="RequiresAzurLaneClosedException">Azur Lane is running.</exception>
    /// <exception cref="ModBusyException">This mod is already being installed or uninstalled.</exception>
    /// <exception cref="ModUninstallFailedException">Whether Azur Lane is running could not be checked, or deleting a file failed.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">
    /// The game's files cannot be reached (Shizuku is not running or has not allowed the app).
    /// When that happens partway, the mod is left as a broken install, as with any failed uninstall.
    /// </exception>
    public Task UninstallAsync(Mod mod, CancellationToken cancellationToken = default) =>
        RunUninstallAsync(mod, reportsProgress: true, cancellationToken);

    /// <summary>
    /// Remove a mod as <see cref="UninstallAsync"/> does, as one step of a larger progress operation (<see cref="ModGroupInstaller"/>): it starts none of its own.
    /// </summary>
    internal Task UninstallAsStepAsync(Mod mod, CancellationToken cancellationToken) =>
        RunUninstallAsync(mod, reportsProgress: false, cancellationToken);

    /// <summary>
    /// Compare the game's files with what the installed mods should have put there, and find the mods that are in the game although the app did not install them.
    /// A mod whose file is gone or different (a game update or repair replaced it) becomes "no longer applied".
    /// A mod that is not installed, or no longer applied, whose files are in the game (copied in by hand, or installed before the app's data was cleared) becomes
    ///  "installed", or a "broken install" when only some of them are; what it holds is the files that matched.
    /// A broken install is looked for the same way: it becomes "installed" when all its files are in the game, stays broken holding the ones that are when some are,
    ///  and becomes "no longer applied" when none are.
    /// A matching file the game's hash lists name as the game's own counts for nothing: some mods include game files unchanged, and those match on every phone.
    /// A mod that is actually being installed or removed right now is left alone; one still marked that way with nothing actually running (the app was closed mid-way,
    ///  for example) becomes "broken install".
    /// Each directory the mods' files are in is listed once for the whole check, and only a file with the size it should have is hashed.
    /// Every mod's chip hides together at the start (see <see cref="ModInstallActivity.Checking"/>), including a mod that is not installed and so has nothing to check,
    ///  and each one comes back as soon as its own turn is done.
    /// The mods are checked in groups, each group's files hashed together, and several groups at once, as many as half the processors.
    /// Does nothing while Azur Lane is not installed: there are no game files to compare against.
    /// When the game's files cannot be reached, the check stops quietly and says so in its result; it never asks for Shizuku itself.
    /// One check runs at a time: a call while one runs waits for that one and gets its result.
    /// Cancelling <paramref name="cancellationToken"/> only stops this call's waiting; the check itself runs to its end.
    /// </summary>
    public Task<InstalledModsCheckResult> VerifyInstalledAsync(CancellationToken cancellationToken = default)
    {
        Task<InstalledModsCheckResult> check;
        lock (_checkLock)
        {
            if (_runningCheck is null || _runningCheck.IsCompleted)
                _runningCheck = Task.Run(CheckInstalledAsync, CancellationToken.None);

            check = _runningCheck;
        }

        return check.WaitAsync(cancellationToken);
    }

    /// <summary>
    /// What is being done to the mod right now: <see cref="ModInstallActivity.Checking"/> while the running check has yet to finish with it, for example.
    /// A card created while something runs starts from this, as it missed the report that the activity began.
    /// </summary>
    public ModInstallActivity GetActivity(Guid modId) =>
        _activities.GetValueOrDefault(modId, ModInstallActivity.None);

    private async Task<InstalledModsCheckResult> CheckInstalledAsync()
    {
        if (!_gameLauncher.IsInstalled)
            return InstalledModsCheckResult.GameNotInstalled;

        IReadOnlyList<Mod> mods = await _modCatalogStore.GetModsAsync();

        foreach (Mod mod in mods)
            Report(mod.Id, ModInstallActivity.Checking);

        // Every mod the check looks at is planned before the first check.
        // When it stops early, the steps it did not reach stay unfinished; the operation ends all the same.
        using ProgressOperation operation = _progressService.StartOperation(ModInstallProgressKind.VerifyInstalled);
        IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles = new Dictionary<string, AzurLaneFileEntry>();
        Dictionary<Guid, ProgressStep> steps = [];

        // The hash lists are only read once a file matches a mod that may be in the game, and then only once.
        Lazy<Task<GameHashList?>> hashList = new Lazy<Task<GameHashList?>>(ReadHashListOnceAsync);

        // When the game's files become unreachable, Parallel.ForEachAsync starts no further groups and passes the exception on once the running ones stopped.
        ParallelOptions options = new ParallelOptions { MaxDegreeOfParallelism = GroupsCheckedAtOnce };
        try
        {
            gameFiles = await ListGameFilesAsync(mods, CancellationToken.None);

            IEnumerable<Mod> checkedModQuery =
                from mod in mods
                where IsLookedAtByCheck(mod) || (MayBeFoundInGame(mod) && HasFileOfItsSize(mod, gameFiles))
                select mod;

            foreach (Mod mod in checkedModQuery)
                steps[mod.Id] = operation.AddStep(mod.Id);

            await Parallel.ForEachAsync(SplitIntoCheckGroups(mods), options, CheckAndReportAsync);

            return InstalledModsCheckResult.Checked;
        }
        catch (AzurLaneFileAccessUnavailableException)
        {
            return InstalledModsCheckResult.GameFilesUnreachable;
        }
        finally
        {
            // A mod not reached because the game's files became unreachable partway still gets its chip back.
            foreach (Mod mod in mods)
                Report(mod.Id);
        }

        async ValueTask CheckAndReportAsync(Mod[] group, CancellationToken groupCancellationToken)
        {
            foreach (Mod mod in group)
                steps.GetValueOrDefault(mod.Id)?.Start();

            CheckedFileHashes hashes = await HashForCheckAsync(group, gameFiles, hashList, groupCancellationToken);

            foreach (Mod mod in group)
            {
                await CheckOneAsync(mod, gameFiles, hashes, groupCancellationToken);

                steps.GetValueOrDefault(mod.Id)?.Finish();
                Report(mod.Id);
            }
        }

        Task<GameHashList?> ReadHashListOnceAsync() =>
            ReadHashListOrNoneAsync(CancellationToken.None);
    }

    // What InstallAsync and InstallAsStepAsync do; reportsProgress says whether it is a progress operation of its own.
    private async Task RunInstallAsync(Mod mod, ModInstallReplacement replacement, Lazy<Task<GameHashList?>> lazyHashList, bool reportsProgress, CancellationToken cancellationToken)
    {
        EnsureGameIsInstalled();

        try
        {
            await EnsureGameIsNotRunningAsync(cancellationToken);
        }
        catch (AzurLaneFileAccessException exception) when (exception is not AzurLaneFileAccessUnavailableException)
        {
            throw new ModInstallFailedException(mod, exception);
        }

        // Another install or uninstall can change what is in the way while this one waits for the gates, so the conflicts are looked up again once the gates are held, and
        //  only that answer counts.
        IReadOnlyList<Mod> possibleConflicts = await FindConflictsAsync(mod, cancellationToken);
        List<Mod> modsToLock = [mod, .. possibleConflicts];
        IReadOnlyList<SemaphoreSlim> gates = await EnterExclusiveAsync(modsToLock, cancellationToken);
        try
        {
            IReadOnlyList<Mod> conflicts = await FindConflictsAsync(mod, cancellationToken);
            if (replacement != ModInstallReplacement.InstalledModsAndUnknownModdedFiles)
            {
                IReadOnlyList<string> unknownModdedFiles = await CompareWithHashListAsync(mod, lazyHashList, cancellationToken);
                bool isStoppedByMods = replacement == ModInstallReplacement.Nothing && conflicts.Count > 0;
                if (isStoppedByMods || unknownModdedFiles.Count > 0)
                    throw new ModConflictException(mod, conflicts, unknownModdedFiles);
            }

            // A conflict that turned up while waiting is not locked, so it may be busy itself.
            if (conflicts.Any(conflict => !modsToLock.Any(locked => locked.Id == conflict.Id)))
                throw new ModBusyException(mod);

            await InstallFilesAsync(mod, conflicts, reportsProgress, cancellationToken);
        }
        finally
        {
            Report(mod.Id);
            ReleaseAll(gates);
        }
    }

    // What UninstallAsync and UninstallAsStepAsync do; reportsProgress says whether it is a progress operation of its own.
    private async Task RunUninstallAsync(Mod mod, bool reportsProgress, CancellationToken cancellationToken)
    {
        EnsureGameIsInstalled();

        try
        {
            await EnsureGameIsNotRunningAsync(cancellationToken);
        }
        catch (AzurLaneFileAccessException exception) when (exception is not AzurLaneFileAccessUnavailableException)
        {
            throw new ModUninstallFailedException(mod, exception);
        }

        IReadOnlyList<SemaphoreSlim> gates = await EnterExclusiveAsync([mod], cancellationToken);
        try
        {
            // What happened to the mod while this waited for its gate counts: an uninstall before this one may have removed it from the catalog already.
            Mod? current = await _modCatalogStore.GetModAsync(mod.Id, cancellationToken);
            if (current is null)
                return;

            // Ends on every path, before the gate is released.
            using ProgressOperation? operation = reportsProgress ? _progressService.StartOperation(ModInstallProgressKind.Uninstall, mod.Id) : null;
            await UninstallFilesAsync(current, operation, cancellationToken);
        }
        finally
        {
            Report(mod.Id);
            ReleaseAll(gates);
        }
    }

    // The actual install: no awareness of any gate at all, so it is safe to call directly (never through InstallAsync) while mod's and every one of conflicts' gates
    //  are already held.
    // Its progress operation, if it reports any, ends on every path; each conflict's uninstall is a nested group in it.
    private async Task InstallFilesAsync(Mod mod, IReadOnlyList<Mod> conflicts, bool reportsProgress, CancellationToken cancellationToken)
    {
        EnsureFilesAreOnThePhone(mod);

        using ProgressOperation? operation = reportsProgress ? _progressService.StartOperation(ModInstallProgressKind.Install, mod.Id) : null;

        ModInstallStatus previousStatus = mod.InstallState?.Status ?? ModInstallStatus.NotInstalled;
        await SetStateAsync(mod.Id, ModInstallStatus.Installing);

        try
        {
            foreach (Mod conflict in conflicts)
                await UninstallFilesAsync(conflict, operation?.AddGroup(ModInstallProgressKind.Uninstall, conflict.Id), cancellationToken);
        }
        catch (Exception exception) when (exception is ModUninstallFailedException or AzurLaneFileAccessUnavailableException or OperationCanceledException)
        {
            await SetStateAsync(mod.Id, previousStatus);

            throw;
        }

        await WriteFilesAsync(mod, operation, cancellationToken);
        await SetStateAsync(mod.Id, ModInstallStatus.Installed, ToInstalledFiles(mod));
    }

    // The actual uninstall: no awareness of any gate at all, so it is safe to call directly (never through UninstallAsync) while mod's gate is already held - which is
    //  exactly what InstallFilesAsync does, replacing a conflict.
    // It starts no progress operation of its own: progressGroup is the Uninstall operation of a plain uninstall, or the Uninstall group a replacing install adds for
    //  this conflict; without one, nothing is reported.
    private async Task UninstallFilesAsync(Mod mod, ProgressGroup? progressGroup, CancellationToken cancellationToken)
    {
        // Nothing of a mod that is not installed is in the game, and the files at its paths are the game's own or another mod's.
        if (mod.InstallState is null || mod.InstallState.Status == ModInstallStatus.NotInstalled)
        {
            await TryRemoveDeletedOnModServerAsync(mod.Id);
            return;
        }

        await SetStateAsync(mod.Id, ModInstallStatus.Uninstalling);

        try
        {
            await DeleteFilesAsync(mod, progressGroup, cancellationToken);
        }
        catch (Exception exception) when (exception is AzurLaneFileAccessException or OperationCanceledException)
        {
            await SetStateAsync(mod.Id, ModInstallStatus.BrokenInstall);

            // The app asks for Shizuku on this one, so it passes as it is.
            if (exception is AzurLaneFileAccessUnavailableException)
                throw;

            throw new ModUninstallFailedException(mod, exception);
        }

        if (!await TryRemoveDeletedOnModServerAsync(mod.Id))
            await SetStateAsync(mod.Id, ModInstallStatus.NotInstalled);
    }

    // A mod the mod server no longer has was only kept to be uninstalled; once it is, it goes, as a sync would have removed it.
    // False when the mod server still has the mod (or the catalog no longer does), and nothing was removed.
    // Its gate is held by whoever called this, and dropping it from the dictionary does not take it from them.
    // It cannot be cancelled: the mod's files are out of the game already, and stopping here would leave it "uninstalling".
    private async Task<bool> TryRemoveDeletedOnModServerAsync(Guid modId)
    {
        Mod? current = await _modCatalogStore.GetModAsync(modId);
        if (current is null || current.InstallState is null || !current.InstallState.IsDeletedOnModServer)
            return false;

        await _modCatalogStore.RemoveModAsync(modId);
        _localModStorage.DeleteModDirectory(current);
        _modGates.TryRemove(modId, out _);
        _eventBus.Publish(new ModInstallStateChanged(modId));
        return true;
    }

    // An installed mod is compared against the files its install wrote.
    // A mod mid-install/removal is skipped when that is actually still running (its gate is held); when it is not, the mod was cut short and becomes a broken install.
    // A mod that is not installed, or no longer applied, is looked for in the game.
    // A broken install is looked for in the game again, as its files may have come back or gone since.
    // The game's files mod's check compares were hashed beforehand, in hashes.
    private async Task CheckOneAsync(Mod mod, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles, CheckedFileHashes hashes, CancellationToken cancellationToken)
    {
        if (mod.InstallState?.Status is ModInstallStatus.Installing or ModInstallStatus.Uninstalling)
        {
            await MarkStaleIfFreeAsync(mod, cancellationToken);

            return;
        }

        if (MayBeFoundInGame(mod))
        {
            await FindInGameAsync(mod, gameFiles, hashes, cancellationToken);

            return;
        }

        if (IsBrokenInstall(mod))
        {
            await CheckBrokenInstallAsync(mod, gameFiles, hashes, cancellationToken);

            return;
        }

        if (mod.InstallState?.Status != ModInstallStatus.Installed)
            return;

        if (!IsIntact(mod, hashes))
            await MarkNoLongerAppliedIfFreeAsync(mod.Id, cancellationToken);
    }

    // A mod is found when at least one of its files that is not the game's own is in the game: installed when all of them are, a broken install otherwise.
    private async Task FindInGameAsync(Mod mod, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles, CheckedFileHashes hashes, CancellationToken cancellationToken)
    {
        ModFilesInGame filesInGame = MatchFilesInGame(mod, gameFiles, hashes);
        if (!filesInGame.HasChangedFile)
            return;

        ModInstallStatus status = filesInGame.Files.Count == mod.Files.Count ? ModInstallStatus.Installed : ModInstallStatus.BrokenInstall;
        await MarkCheckedIfFreeAsync(mod.Id, status, filesInGame.Files, MayBeFoundInGame, cancellationToken);
    }

    // A broken install holds the files that are in the game now: installed when all of them are, still broken when some are, and no longer applied when none are, or
    //  only the game's own.
    private async Task CheckBrokenInstallAsync(Mod mod, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles, CheckedFileHashes hashes, CancellationToken cancellationToken)
    {
        ModFilesInGame filesInGame = MatchFilesInGame(mod, gameFiles, hashes);

        if (!filesInGame.HasChangedFile)
        {
            await MarkCheckedIfFreeAsync(mod.Id, ModInstallStatus.NoLongerApplied, [], IsBrokenInstall, cancellationToken);

            return;
        }

        ModInstallStatus status = filesInGame.Files.Count == mod.Files.Count ? ModInstallStatus.Installed : ModInstallStatus.BrokenInstall;
        await MarkCheckedIfFreeAsync(mod.Id, status, filesInGame.Files, IsBrokenInstall, cancellationToken);
    }

    // A file of the mod is in the game when the game's file has its size and SHA-256.
    // A matching file the hash lists name with its size and MD5 is the game's own, which some mods include unchanged: it is no sign of the mod.
    // A file that matched but was gone by the time it was hashed by MD5 is not in the game.
    private static ModFilesInGame MatchFilesInGame(Mod mod, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles, CheckedFileHashes hashes)
    {
        List<ModFile> matchingFiles = GetMatchingFiles(mod, gameFiles, hashes.Sha256);
        if (matchingFiles.Count == 0)
            return new ModFilesInGame([], false);

        GameHashList? list = hashes.HashList;
        if (list is null)
            return new ModFilesInGame(ToInstalledFiles(mod.Id, matchingFiles), true);

        IEnumerable<ModFile> stillThereQuery =
            from file in matchingFiles
            where hashes.Md5.ContainsKey(GetGamePath(file))
            select file;

        List<ModFile> stillThereFiles = stillThereQuery.ToList();
        bool hasChangedFile = stillThereFiles.Exists(file => !list.IsGameOwnFile(file.TargetPath, file.ContentLength, hashes.Md5[GetGamePath(file)]));

        return new ModFilesInGame(ToInstalledFiles(mod.Id, stillThereFiles), hasChangedFile);
    }

    // The files of mod that have the size and SHA-256 of the game's file at their path.
    private static List<ModFile> GetMatchingFiles(Mod mod, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles, IReadOnlyDictionary<string, string> sha256Hashes)
    {
        IEnumerable<ModFile> query =
            from file in mod.Files
            where HasSizeInGame(gameFiles, GetGamePath(file), file.ContentLength)
            where HasHash(sha256Hashes, GetGamePath(file), file.ContentHash)
            select file;

        return query.ToList();
    }

    // The hashes the check of mods compares, each kind in one command for them all: first the SHA-256 of every file a check compares, then, only when a file of a mod
    //  looked for in the game matched and the game has hash lists, the MD5 of each such file.
    private async Task<CheckedFileHashes> HashForCheckAsync(IReadOnlyList<Mod> mods, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles,
        Lazy<Task<GameHashList?>> hashList, CancellationToken cancellationToken)
    {
        IEnumerable<string> sha256PathQuery =
            from mod in mods
            from gamePath in GetGamePathsToHash(mod, gameFiles)
            select gamePath;

        List<string> sha256Paths = sha256PathQuery.Distinct().ToList();
        IReadOnlyDictionary<string, string> sha256Hashes = await HashGameFilesAsync(sha256Paths, AzurLaneFileHashAlgorithm.Sha256, cancellationToken);

        IEnumerable<string> matchingPathQuery =
            from mod in mods
            where IsLookedForInGame(mod)
            from file in GetMatchingFiles(mod, gameFiles, sha256Hashes)
            select GetGamePath(file);

        List<string> matchingPaths = matchingPathQuery.Distinct().ToList();
        if (matchingPaths.Count == 0)
            return new CheckedFileHashes(sha256Hashes, NoHashes, null);

        GameHashList? list = await hashList.Value;
        if (list is null)
            return new CheckedFileHashes(sha256Hashes, NoHashes, null);

        IReadOnlyDictionary<string, string> md5Hashes = await HashGameFilesAsync(matchingPaths, AzurLaneFileHashAlgorithm.Md5, cancellationToken);

        return new CheckedFileHashes(sha256Hashes, md5Hashes, list);
    }

    // The files mod's check compares by SHA-256: those of a mod looked for in the game that have the size of its own file, and all of an installed mod's files when
    //  each has the size its install wrote (one that does not already shows the mod is no longer applied).
    private static List<string> GetGamePathsToHash(Mod mod, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles)
    {
        if (IsLookedForInGame(mod))
        {
            IEnumerable<string> sameSizeQuery =
                from file in mod.Files
                where HasSizeInGame(gameFiles, GetGamePath(file), file.ContentLength)
                select GetGamePath(file);

            return sameSizeQuery.ToList();
        }

        if (mod.InstallState?.Status != ModInstallStatus.Installed)
            return [];

        IReadOnlyList<InstalledModFile> files = GetFilesInGame(mod);
        if (!files.All(file => HasSizeInGame(gameFiles, GetGamePath(file.TargetPath), file.ContentLength)))
            return [];

        IEnumerable<string> installedQuery =
            from file in files
            select GetGamePath(file.TargetPath);

        return installedQuery.ToList();
    }

    // A small library is spread over every group checked at once; a large one is split into groups of at most MostModsHashedTogether.
    private static IEnumerable<Mod[]> SplitIntoCheckGroups(IReadOnlyList<Mod> mods)
    {
        int groupSize = Math.Clamp((mods.Count + GroupsCheckedAtOnce - 1) / GroupsCheckedAtOnce, 1, MostModsHashedTogether);

        return mods.Chunk(groupSize);
    }

    // An install or uninstall since the check read the mod may have changed it, so only a mod that is free and still as the check saw it (isStillAsChecked) is marked.
    private async Task MarkCheckedIfFreeAsync(Guid modId, ModInstallStatus status, IReadOnlyList<InstalledModFile> filesInGame, Func<Mod, bool> isStillAsChecked,
        CancellationToken cancellationToken)
    {
        SemaphoreSlim gate = GetGate(modId);

        if (!await gate.WaitAsync(TimeSpan.Zero, cancellationToken))
            return;

        try
        {
            Mod? current = await _modCatalogStore.GetModAsync(modId, cancellationToken);
            if (current is not null && isStillAsChecked(current))
                await SetStateAsync(modId, status, filesInGame);
        }
        finally
        {
            gate.Release();
        }
    }

    // An uninstall since the check read the mod may have changed it or removed it from the catalog, so only a mod that is free and still installed is marked.
    private async Task MarkNoLongerAppliedIfFreeAsync(Guid modId, CancellationToken cancellationToken)
    {
        SemaphoreSlim gate = GetGate(modId);

        if (!await gate.WaitAsync(TimeSpan.Zero, cancellationToken))
            return;

        try
        {
            Mod? current = await _modCatalogStore.GetModAsync(modId, cancellationToken);
            if (current?.InstallState?.Status == ModInstallStatus.Installed)
                await SetStateAsync(modId, ModInstallStatus.NoLongerApplied);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task MarkStaleIfFreeAsync(Mod mod, CancellationToken cancellationToken)
    {
        SemaphoreSlim gate = GetGate(mod.Id);

        if (!await gate.WaitAsync(TimeSpan.Zero, cancellationToken))
            return;

        try
        {
            // The install or uninstall the check saw may have finished since, and an uninstall may have removed the mod from the catalog.
            Mod? current = await _modCatalogStore.GetModAsync(mod.Id, cancellationToken);
            if (current?.InstallState?.Status is ModInstallStatus.Installing or ModInstallStatus.Uninstalling)
                await SetStateAsync(mod.Id, ModInstallStatus.BrokenInstall);
        }
        finally
        {
            gate.Release();
        }
    }

    private static bool MayHaveGameFiles(Mod mod) =>
        mod.InstallState?.Status is ModInstallStatus.Installed or ModInstallStatus.BrokenInstall or ModInstallStatus.Installing or ModInstallStatus.Uninstalling;

    // The installed mods CheckOneAsync does something with; the others have nothing to check, but for those it looks for in the game.
    private static bool IsLookedAtByCheck(Mod mod) =>
        mod.InstallState?.Status is ModInstallStatus.Installed or ModInstallStatus.BrokenInstall or ModInstallStatus.Installing or ModInstallStatus.Uninstalling;

    private static bool IsBrokenInstall(Mod mod) =>
        mod.InstallState?.Status == ModInstallStatus.BrokenInstall;

    // A mod whose files CheckOneAsync matches with the game's: one it looks for in the game, or a broken install.
    private static bool IsLookedForInGame(Mod mod) =>
        MayBeFoundInGame(mod) || IsBrokenInstall(mod);

    // A mod the check looks for in the game: nothing of it is installed as far as the app knows.
    // A mod the mod server deleted is only kept while some of it may be in the game, and goes once it is not.
    private static bool MayBeFoundInGame(Mod mod) =>
        mod.Files.Count > 0
        && (mod.InstallState is null || (mod.InstallState.Status is ModInstallStatus.NotInstalled or ModInstallStatus.NoLongerApplied && !mod.InstallState.IsDeletedOnModServer));

    private static bool HasFileOfItsSize(Mod mod, IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles) =>
        mod.Files.Any(file => HasSizeInGame(gameFiles, GetGamePath(file), file.ContentLength));

    private static bool HasSizeInGame(IReadOnlyDictionary<string, AzurLaneFileEntry> gameFiles, string gamePath, long length) =>
        gameFiles.TryGetValue(gamePath, out AzurLaneFileEntry? entry) && entry.Length == length;

    // The game paths the check needs the size of, in each of their directories: an installed mod's files, and all files of a mod it looks for in the game or of a
    //  broken install.
    private async Task<IReadOnlyDictionary<string, AzurLaneFileEntry>> ListGameFilesAsync(IReadOnlyList<Mod> mods, CancellationToken cancellationToken)
    {
        IEnumerable<string> installedPathQuery =
            from mod in mods
            where mod.InstallState?.Status == ModInstallStatus.Installed
            from file in GetFilesInGame(mod)
            select file.TargetPath;

        IEnumerable<string> foundPathQuery =
            from mod in mods
            where MayBeFoundInGame(mod) || IsBrokenInstall(mod)
            from file in mod.Files
            select file.TargetPath;

        return await ListDirectoriesOfAsync(installedPathQuery.Concat(foundPathQuery), cancellationToken);
    }

    // The files in each directory one of targetPaths is in, by their full path, each directory listed once.
    private async Task<IReadOnlyDictionary<string, AzurLaneFileEntry>> ListDirectoriesOfAsync(IEnumerable<string> targetPaths, CancellationToken cancellationToken)
    {
        IEnumerable<string> directoryQuery =
            from targetPath in targetPaths
            select GetParentDirectory(GetGamePath(targetPath));

        Dictionary<string, AzurLaneFileEntry> files = new Dictionary<string, AzurLaneFileEntry>(StringComparer.Ordinal);
        foreach (string directory in directoryQuery.Distinct())
        {
            foreach (AzurLaneFileEntry entry in await ListOrEmptyAsync(directory, cancellationToken))
            {
                if (!entry.IsDirectory)
                    files[entry.FullPath] = entry;
            }
        }

        return files;
    }

    // A step per path in progressGroup, in their order, each with mod's id and the path in the game.
    // Without a group the steps are null: nothing is reported.
    private static IReadOnlyList<ProgressStep?> PlanFileSteps(ProgressGroup? progressGroup, Guid modId, IEnumerable<string> targetPaths)
    {
        IEnumerable<ProgressStep?> query =
            from targetPath in targetPaths
            select progressGroup?.AddStep(modId, targetPath);

        return query.ToList();
    }

    // The files of mod that may be in the game: what its last install wrote.
    // A mod with no such record (one that is being installed for the first time, or a broken first install) may have any of its own files there.
    private static IReadOnlyList<InstalledModFile> GetFilesInGame(Mod mod) =>
        mod.InstallState is not null && mod.InstallState.Files.Count > 0 ? mod.InstallState.Files : ToInstalledFiles(mod);

    private static IReadOnlyList<InstalledModFile> ToInstalledFiles(Mod mod) =>
        ToInstalledFiles(mod.Id, mod.Files);

    private static IReadOnlyList<InstalledModFile> ToInstalledFiles(Guid modId, IEnumerable<ModFile> files)
    {
        IEnumerable<InstalledModFile> query =
            from file in files
            select new InstalledModFile { ModId = modId, TargetPath = file.TargetPath, ContentHash = file.ContentHash, ContentLength = file.ContentLength };

        return query.ToList();
    }

    // The files an earlier install of mod wrote, at paths its current version no longer has.
    private static IReadOnlyList<InstalledModFile> GetFilesRemovedSinceInstall(Mod mod)
    {
        if (mod.InstallState is null)
            return [];

        IEnumerable<string> currentPathQuery =
            from file in mod.Files
            select file.TargetPath;

        HashSet<string> currentPaths = currentPathQuery.ToHashSet();

        IEnumerable<InstalledModFile> query =
            from installedFile in mod.InstallState.Files
            where !currentPaths.Contains(installedFile.TargetPath)
            select installedFile;

        return query.ToList();
    }

    private SemaphoreSlim GetGate(Guid modId) =>
        _modGates.GetOrAdd(modId, static _ => new SemaphoreSlim(1, 1));

    // Enters every one of modIds' gates together, in a fixed order (sorted by id) so two calls that need overlapping sets of mods can never deadlock against each other.
    // Waits up to ExclusiveEnterTimeout before giving up, so two operations on unrelated mods, or two that briefly overlap, do not have to fail outright.
    private async Task<IReadOnlyList<SemaphoreSlim>> EnterExclusiveAsync(IReadOnlyList<Mod> mods, CancellationToken cancellationToken)
    {
        List<SemaphoreSlim> entered = [];

        try
        {
            foreach (Mod mod in mods.DistinctBy(mod => mod.Id).OrderBy(mod => mod.Id))
            {
                SemaphoreSlim gate = GetGate(mod.Id);
                if (!await gate.WaitAsync(ExclusiveEnterTimeout, cancellationToken))
                    throw new ModBusyException(mod);

                entered.Add(gate);
            }

            return entered;
        }
        catch
        {
            ReleaseAll(entered);

            throw;
        }
    }

    private static void ReleaseAll(IReadOnlyList<SemaphoreSlim> gates)
    {
        foreach (SemaphoreSlim gate in gates)
            gate.Release();
    }

    // A mod removed by a sync (deleted on the Api) no longer needs its gate; otherwise the dictionary would grow for as long as the app runs.
    // A gate that is currently held is not affected - only the dictionary entry is dropped, not the semaphore whoever is still holding it is using.
    private void ForgetRemovedMods(ModCatalogChanged catalogChange)
    {
        foreach (Mod removedMod in catalogChange.RemovedMods)
            _modGates.TryRemove(removedMod.Id, out _);
    }

    // The list does not offer an install for a mod that is not fully synced; this is for a file that went missing since.
    private void EnsureFilesAreOnThePhone(Mod mod)
    {
        if (!_localModStorage.IsFullyPresent(mod))
            throw new ModNotFullySyncedException(mod);
    }

    // Without this, Shizuku (running as root) would happily write or delete files under a game data directory that does not exist, leaving the mod marked installed
    //  with nothing real behind it.
    private void EnsureGameIsInstalled()
    {
        if (!_gameLauncher.IsInstalled)
            throw new RequiresAzurLaneInstalledException();
    }

    // The game may have a bundle file open while it runs; replacing or deleting it from underneath the running process is unverified and not worth the risk, so the
    //  app asks the user to close it first instead (see rule-never-stop-azur-lane-from-the-app: the app itself must never stop the game).
    // Left to each caller (InstallAsync/UninstallAsync) to wrap a failed check into its own exception type; this method only knows there is a check to make, not which
    //  operation it is being made for.
    private async Task EnsureGameIsNotRunningAsync(CancellationToken cancellationToken)
    {
        if (await _gameProcessChecker.IsGameRunningAsync(cancellationToken))
            throw new RequiresAzurLaneClosedException();
    }

    // Every file is planned as a step in progressGroup before the first one is written; a file's step finishes once its hash was checked.
    // The clean-up after a failure reports no progress of its own.
    // Installed again over an earlier version (an edit since), the files that version wrote and this one no longer has are taken out first, and the game repairs them.
    // Until the install is done, the record holds what may be in the game: the earlier version's files and this one's, so a failure or a closed app leaves nothing an
    //  uninstall would not find.
    private async Task WriteFilesAsync(Mod mod, ProgressGroup? progressGroup, CancellationToken cancellationToken)
    {
        IReadOnlyList<ProgressStep?> fileSteps = PlanFileSteps(progressGroup, mod.Id, mod.Files.Select(file => file.TargetPath));
        IReadOnlyList<InstalledModFile> earlierFiles = mod.InstallState?.Files ?? [];
        List<string> writtenPaths = [];

        await SetStateAsync(mod.Id, ModInstallStatus.Installing, [.. ToInstalledFiles(mod), .. GetFilesRemovedSinceInstall(mod)]);

        try
        {
            foreach (InstalledModFile removedFile in GetFilesRemovedSinceInstall(mod))
                await _fileWriter.DeleteAsync(GetGamePath(removedFile.TargetPath), cancellationToken: cancellationToken);

            IEnumerable<string> directoryQuery =
                from file in mod.Files
                select GetParentDirectory(GetGamePath(file));

            foreach (string directory in directoryQuery.Distinct())
                await _fileWriter.CreateDirectoryAsync(directory, cancellationToken);

            foreach ((ModFile file, ProgressStep? step) in mod.Files.Zip(fileSteps))
            {
                step?.Start();
                string gamePath = GetGamePath(file);
                await using (FileStream source = File.OpenRead(_localModStorage.GetFilePath(mod, file)))
                    await _fileWriter.WriteAsync(gamePath, source, cancellationToken);

                writtenPaths.Add(file.TargetPath);

                IReadOnlyDictionary<string, string> writtenHashes = await HashGameFilesAsync([gamePath], AzurLaneFileHashAlgorithm.Sha256, cancellationToken);
                if (!HasHash(writtenHashes, gamePath, file.ContentHash))
                    throw new ModInstallFailedException(mod);

                step?.Finish();
            }
        }
        catch (Exception exception) when (exception is AzurLaneFileAccessException or IOException or ModInstallFailedException or OperationCanceledException)
        {
            await CleanUpAfterFailedInstallAsync(mod, [.. writtenPaths, .. earlierFiles.Select(file => file.TargetPath)]);

            // The app asks for Shizuku on an unreachable game, so that one passes as it is too.
            if (exception is OperationCanceledException or ModInstallFailedException or AzurLaneFileAccessUnavailableException)
                throw;

            throw new ModInstallFailedException(mod, exception);
        }
    }

    // What the failed attempt wrote is deleted again (the game repairs what it replaced), and so is what an earlier version of the mod wrote: that version is no
    //  longer on the phone to put back.
    // When even that fails, some files of the mod may still be in the game.
    private async Task CleanUpAfterFailedInstallAsync(Mod mod, IReadOnlyList<string> pathsToDelete)
    {
        Report(mod.Id, ModInstallActivity.CleaningUp);

        try
        {
            foreach (string targetPath in pathsToDelete.Distinct())
                await _fileWriter.DeleteAsync(GetGamePath(targetPath));

            await SetStateAsync(mod.Id, ModInstallStatus.NotInstalled);
        }
        catch (AzurLaneFileAccessException)
        {
            await SetStateAsync(mod.Id, ModInstallStatus.BrokenInstall);
        }
    }

    // The files the mod's install wrote are deleted, also those an edit since took out of the mod.
    // A path another installed mod's files are at is left alone: after a game update replaced a file of this mod ("no longer applied"), another mod can be installed there.
    // A mod being installed right now does not count: it is the one this uninstall makes room for, and writes over these paths anyway.
    // Every file is planned as a step in progressGroup before the first one is deleted.
    private async Task DeleteFilesAsync(Mod mod, ProgressGroup? progressGroup, CancellationToken cancellationToken)
    {
        IReadOnlyList<Mod> mods = await _modCatalogStore.GetModsAsync(cancellationToken);
        IEnumerable<string> otherPathQuery =
            from other in mods
            where other.Id != mod.Id
            where other.InstallState?.Status is ModInstallStatus.Installed or ModInstallStatus.BrokenInstall
            from file in GetFilesInGame(other)
            select file.TargetPath;

        HashSet<string> otherPaths = otherPathQuery.ToHashSet();

        IEnumerable<InstalledModFile> fileQuery =
            from file in GetFilesInGame(mod)
            where !otherPaths.Contains(file.TargetPath)
            select file;

        List<InstalledModFile> filesInGame = fileQuery.ToList();
        IReadOnlyList<ProgressStep?> fileSteps = PlanFileSteps(progressGroup, mod.Id, filesInGame.Select(file => file.TargetPath));

        foreach ((InstalledModFile file, ProgressStep? step) in filesInGame.Zip(fileSteps))
        {
            step?.Start();
            await _fileWriter.DeleteAsync(GetGamePath(file.TargetPath), cancellationToken: cancellationToken);
            step?.Finish();
        }
    }

    // A file counts as intact when it has the hash the install wrote.
    // Only files with the size the install wrote were hashed (see GetGamePathsToHash), so most changed files are found without hashing them.
    private static bool IsIntact(Mod mod, CheckedFileHashes hashes) =>
        GetFilesInGame(mod).All(file => HasHash(hashes.Sha256, GetGamePath(file.TargetPath), file.ContentHash));

    private async Task<IReadOnlyList<AzurLaneFileEntry>> ListOrEmptyAsync(string directory, CancellationToken cancellationToken)
    {
        try
        {
            return await _fileReader.ListAsync(directory, cancellationToken);
        }
        catch (AzurLaneFileNotFoundException)
        {
            return [];
        }
    }

    // The hash of each file at gamePaths, by its path; a file that is not there is left out.
    private async Task<IReadOnlyDictionary<string, string>> HashGameFilesAsync(IReadOnlyList<string> gamePaths, AzurLaneFileHashAlgorithm algorithm,
        CancellationToken cancellationToken)
    {
        if (gamePaths.Count == 0)
            return new Dictionary<string, string>();

        return await _fileReader.HashFilesAsync(gamePaths, algorithm, cancellationToken);
    }

    // The game's hash lists; none when the game has none, or when its files directory is not there.
    private async Task<GameHashList?> ReadHashListOrNoneAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _hashListReader.ReadAsync(cancellationToken);
        }
        catch (AzurLaneFileNotFoundException)
        {
            return null;
        }
    }

    private static bool HasHash(IReadOnlyDictionary<string, string> hashes, string gamePath, string expectedHash) =>
        hashes.TryGetValue(gamePath, out string? hash) && string.Equals(hash, expectedHash, StringComparison.OrdinalIgnoreCase);

    private static string GetGamePath(ModFile file) =>
        GetGamePath(file.TargetPath);

    private static string GetGamePath(string targetPath) =>
        $"{AzurLaneGamePaths.GameFilesPath}/{targetPath}";

    private static string GetParentDirectory(string path) =>
        path[..path.LastIndexOf('/')];

    private async Task SetStateAsync(Guid modId, ModInstallStatus status)
    {
        await _modCatalogStore.SetInstallStateAsync(modId, status);
        _eventBus.Publish(new ModInstallStateChanged(modId));
    }

    // filesInGame replaces the record of what may be in the game.
    private async Task SetStateAsync(Guid modId, ModInstallStatus status, IReadOnlyList<InstalledModFile> filesInGame)
    {
        await _modCatalogStore.SetInstallStateAsync(modId, status, filesInGame);
        _eventBus.Publish(new ModInstallStateChanged(modId));
    }

    private void Report(Guid modId, ModInstallActivity activity = ModInstallActivity.None)
    {
        if (activity == ModInstallActivity.None)
            _activities.TryRemove(modId, out ModInstallActivity _);
        else
            _activities[modId] = activity;

        _eventBus.Publish(new ModInstallProgressChanged(modId, activity));
    }

    // The files of a mod that are in the game as the mod has them, and whether one of those is not the game's own.
    private sealed class ModFilesInGame
    {
        public IReadOnlyList<InstalledModFile> Files { get; }

        public bool HasChangedFile { get; }

        public ModFilesInGame(IReadOnlyList<InstalledModFile> files, bool hasChangedFile)
        {
            Files = files;
            HasChangedFile = hasChangedFile;
        }
    }

    // The game's files a group of mods' check compares, hashed by SHA-256 and, for the files that matched a mod looked for in the game, by MD5, each by its game path.
    // A file that was not there when it was hashed is left out.
    // HashList is the game's hash lists, read only when a file was hashed by MD5; none when no file was, or when the game has none.
    private sealed class CheckedFileHashes
    {
        public IReadOnlyDictionary<string, string> Sha256 { get; }

        public IReadOnlyDictionary<string, string> Md5 { get; }

        public GameHashList? HashList { get; }

        public CheckedFileHashes(IReadOnlyDictionary<string, string> sha256, IReadOnlyDictionary<string, string> md5, GameHashList? hashList)
        {
            Sha256 = sha256;
            Md5 = md5;
            HashList = hashList;
        }
    }
}
