using System.Collections.Concurrent;
using System.Security.Cryptography;
using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Data;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// Puts a synced mod into the game and takes it out again. A mod is installed by writing each of its files from the phone's
/// own copy to its game path and reading it back to check the hash; it is removed by deleting them, which the game answers by
/// downloading its own file again. What is installed is recorded in the mod's install state, which only the phone decides.
/// Two mods' files never overlap by definition of "conflict" below, so their installs/removals can run at the same time;
/// only operations that touch the *same* mod are ever serialized against each other.
/// </summary>
public sealed class ModInstaller
{
    private static readonly TimeSpan ExclusiveEnterTimeout = TimeSpan.FromSeconds(5);

    private readonly IAzurLaneFileReader _fileReader;
    private readonly IAzurLaneFileWriter _fileWriter;
    private readonly ModCatalogStore _modCatalogStore;
    private readonly LocalModStorageService _localModStorageService;
    private readonly IGameLauncher _gameLauncher;
    private readonly IAzurLaneGameProcessChecker _gameProcessChecker;
    private readonly IEventBus _eventBus;
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _modGates = [];

    public ModInstaller(IAzurLaneFileReader fileReader, IAzurLaneFileWriter fileWriter, ModCatalogStore modCatalogStore, LocalModStorageService localModStorageService, IGameLauncher gameLauncher, IAzurLaneGameProcessChecker gameProcessChecker, IEventBus eventBus)
    {
        _fileReader = fileReader;
        _fileWriter = fileWriter;
        _modCatalogStore = modCatalogStore;
        _localModStorageService = localModStorageService;
        _gameLauncher = gameLauncher;
        _gameProcessChecker = gameProcessChecker;
        _eventBus = eventBus;

        eventBus.Subscribe<ModCatalogChanged>(ForgetRemovedMods);
    }

    /// <summary>
    /// The mods whose files may be in the game (installed, broken, or being installed or uninstalled right now) that
    /// replace a game file this mod replaces too. Installing the mod takes these out.
    /// </summary>
    public async Task<IReadOnlyList<Mod>> FindConflictsAsync(Mod mod, CancellationToken cancellationToken = default)
    {
        HashSet<string> paths = mod.Files.Select(file => file.TargetPath).ToHashSet();
        IReadOnlyList<Mod> mods = await _modCatalogStore.GetModsAsync(cancellationToken);

        IEnumerable<Mod> query =
            from other in mods
            where other.Id != mod.Id
            where MayHaveGameFiles(other)
            where other.Files.Any(file => paths.Contains(file.TargetPath))
            select other;

        return query.ToList();
    }

    /// <summary>
    /// Install a mod. Mods that replace one of the same game files are taken out first when <paramref name="replaceConflicts"/>
    /// is true. A failed install deletes what it wrote.
    /// </summary>
    /// <exception cref="RequiresAzurLaneInstalledException">Azur Lane is not installed.</exception>
    /// <exception cref="RequiresAzurLaneClosedException">Azur Lane is running.</exception>
    /// <exception cref="ModConflictException">A mod that overlaps was not allowed to be replaced.</exception>
    /// <exception cref="ModNotFullySyncedException">A file of the mod is not completely on the phone.</exception>
    /// <exception cref="ModBusyException">
    /// This mod (or one it would replace) is already being installed or uninstalled, or another mod got in the way while
    /// this install waited for its turn.
    /// </exception>
    /// <exception cref="ModInstallFailedException">Whether Azur Lane is running could not be checked, or writing to the game failed.</exception>
    /// <exception cref="ModUninstallFailedException">A conflicting mod could not be uninstalled to make room for this one.</exception>
    public async Task InstallAsync(Mod mod, bool replaceConflicts, CancellationToken cancellationToken = default)
    {
        EnsureGameIsInstalled();

        try
        {
            await EnsureGameIsNotRunningAsync(cancellationToken);
        }
        catch (AzurLaneFileAccessException exception)
        {
            throw new ModInstallFailedException(mod, exception);
        }

        // Another install or uninstall can change what is in the way while this one waits for the gates, so the conflicts
        // are looked up again once the gates are held, and only that answer counts.
        IReadOnlyList<Mod> possibleConflicts = await FindConflictsAsync(mod, cancellationToken);
        List<Mod> modsToLock = [mod, .. possibleConflicts];
        IReadOnlyList<SemaphoreSlim> gates = await EnterExclusiveAsync(modsToLock, cancellationToken);
        try
        {
            IReadOnlyList<Mod> conflicts = await FindConflictsAsync(mod, cancellationToken);
            if (conflicts.Count > 0 && !replaceConflicts)
                throw new ModConflictException(mod, conflicts);

            // A conflict that turned up while waiting is not locked, so it may be busy itself.
            if (conflicts.Any(conflict => !modsToLock.Any(locked => locked.Id == conflict.Id)))
                throw new ModBusyException(mod);

            await InstallFilesAsync(mod, conflicts, cancellationToken);
        }
        finally
        {
            Report(mod.Id);
            ReleaseAll(gates);
        }
    }

    /// <summary>
    /// Remove a mod: delete its files from the game. A failure leaves the mod as a broken install, and can be repeated.
    /// </summary>
    /// <exception cref="RequiresAzurLaneInstalledException">Azur Lane is not installed.</exception>
    /// <exception cref="RequiresAzurLaneClosedException">Azur Lane is running.</exception>
    /// <exception cref="ModBusyException">This mod is already being installed or uninstalled.</exception>
    /// <exception cref="ModUninstallFailedException">Whether Azur Lane is running could not be checked, or deleting a file failed.</exception>
    public async Task UninstallAsync(Mod mod, CancellationToken cancellationToken = default)
    {
        EnsureGameIsInstalled();

        try
        {
            await EnsureGameIsNotRunningAsync(cancellationToken);
        }
        catch (AzurLaneFileAccessException exception)
        {
            throw new ModUninstallFailedException(mod, exception);
        }

        IReadOnlyList<SemaphoreSlim> gates = await EnterExclusiveAsync([mod], cancellationToken);
        try
        {
            await UninstallFilesAsync(mod, cancellationToken);
        }
        finally
        {
            Report(mod.Id);
            ReleaseAll(gates);
        }
    }

    /// <summary>
    /// Compare the game's files with what the installed mods should have put there. A mod whose file is gone or different (a game
    /// update or repair replaced it) becomes "no longer applied". A mod that is actually being installed or removed right now is
    /// left alone; one still marked that way with nothing actually running (the app was closed mid-way, for example) becomes
    /// "broken install". Every mod's chip hides together at the start (see <see cref="ModInstallActivity.Checking"/>), including
    /// a mod that is not installed and so has nothing to check, and each one comes back as soon as its own turn is done.
    /// Does nothing while Azur Lane is not installed: there are no game files to compare against.
    /// </summary>
    public async Task VerifyInstalledAsync(CancellationToken cancellationToken = default)
    {
        if (!_gameLauncher.IsInstalled)
            return;

        IReadOnlyList<Mod> mods = await _modCatalogStore.GetModsAsync(cancellationToken);

        foreach (Mod mod in mods)
            Report(mod.Id, ModInstallActivity.Checking);

        try
        {
            foreach (Mod mod in mods)
            {
                try
                {
                    await CheckOneAsync(mod, cancellationToken);
                }
                catch (AzurLaneFileAccessUnavailableException)
                {
                    break;
                }

                Report(mod.Id);
            }
        }
        finally
        {
            // A mod not reached because the game's files became unreachable partway still gets its chip back.
            foreach (Mod mod in mods)
                Report(mod.Id);
        }
    }

    // The actual install: no awareness of any gate at all, so it is safe to call directly (never through InstallAsync)
    // while mod's and every one of conflicts' gates are already held.
    private async Task InstallFilesAsync(Mod mod, IReadOnlyList<Mod> conflicts, CancellationToken cancellationToken)
    {
        EnsureFilesAreOnThePhone(mod);

        ModInstallStatus previousStatus = mod.InstallState?.Status ?? ModInstallStatus.NotInstalled;
        await SetStateAsync(mod.Id, ModInstallStatus.Installing);

        try
        {
            foreach (Mod conflict in conflicts)
                await UninstallFilesAsync(conflict, cancellationToken);
        }
        catch (Exception exception) when (exception is ModUninstallFailedException or OperationCanceledException)
        {
            await SetStateAsync(mod.Id, previousStatus);

            throw;
        }

        await WriteFilesAsync(mod, cancellationToken);
        await SetStateAsync(mod.Id, ModInstallStatus.Installed);
    }

    // The actual uninstall: no awareness of any gate at all, so it is safe to call directly (never through UninstallAsync)
    // while mod's gate is already held - which is exactly what InstallFilesAsync does, replacing a conflict.
    private async Task UninstallFilesAsync(Mod mod, CancellationToken cancellationToken)
    {
        await SetStateAsync(mod.Id, ModInstallStatus.Uninstalling);

        try
        {
            await DeleteFilesAsync(mod, cancellationToken);
        }
        catch (Exception exception) when (exception is AzurLaneFileAccessException or OperationCanceledException)
        {
            await SetStateAsync(mod.Id, ModInstallStatus.BrokenInstall);

            throw new ModUninstallFailedException(mod, exception);
        }

        await SetStateAsync(mod.Id, ModInstallStatus.NotInstalled);
    }

    // An installed mod is compared against the game's files. A mod mid-install/removal is skipped when that is actually still
    // running (its gate is held); when it is not, the mod was cut short and becomes a broken install. Anything else (not
    // installed, or not fully synced) has nothing to check.
    private async Task CheckOneAsync(Mod mod, CancellationToken cancellationToken)
    {
        if (mod.InstallState?.Status is ModInstallStatus.Installing or ModInstallStatus.Uninstalling)
        {
            await MarkStaleIfFreeAsync(mod, cancellationToken);

            return;
        }

        if (mod.InstallState?.Status != ModInstallStatus.Installed)
            return;

        if (!await IsIntactAsync(mod, cancellationToken))
            await SetStateAsync(mod.Id, ModInstallStatus.NoLongerApplied);
    }

    private async Task MarkStaleIfFreeAsync(Mod mod, CancellationToken cancellationToken)
    {
        SemaphoreSlim gate = GetGate(mod.Id);

        if (!await gate.WaitAsync(TimeSpan.Zero, cancellationToken))
            return;

        try
        {
            await SetStateAsync(mod.Id, ModInstallStatus.BrokenInstall);
        }
        finally
        {
            gate.Release();
        }
    }

    private static bool MayHaveGameFiles(Mod mod) =>
        mod.InstallState?.Status is ModInstallStatus.Installed or ModInstallStatus.BrokenInstall or ModInstallStatus.Installing or ModInstallStatus.Uninstalling;

    private SemaphoreSlim GetGate(Guid modId) =>
        _modGates.GetOrAdd(modId, static _ => new SemaphoreSlim(1, 1));

    // Enters every one of modIds' gates together, in a fixed order (sorted by id) so two calls that need overlapping sets of
    // mods can never deadlock against each other. Waits up to ExclusiveEnterTimeout before giving up, so two operations on
    // unrelated mods, or two that briefly overlap, do not have to fail outright.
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

    // A mod removed by a sync (deleted on the Api) no longer needs its gate; otherwise the dictionary would grow for as
    // long as the app runs. A gate that is currently held is not affected - only the dictionary entry is dropped, not the
    // semaphore whoever is still holding it is using.
    private void ForgetRemovedMods(ModCatalogChanged catalogChange)
    {
        foreach (Mod removedMod in catalogChange.RemovedMods)
            _modGates.TryRemove(removedMod.Id, out _);
    }

    // The list does not offer an install for a mod that is not fully synced; this is for a file that went missing since.
    private void EnsureFilesAreOnThePhone(Mod mod)
    {
        if (!_localModStorageService.IsFullyPresent(mod))
            throw new ModNotFullySyncedException(mod);
    }

    // Without this, Shizuku (running as root) would happily write or delete files under a game data directory that does not
    // exist, leaving the mod marked installed with nothing real behind it.
    private void EnsureGameIsInstalled()
    {
        if (!_gameLauncher.IsInstalled)
            throw new RequiresAzurLaneInstalledException();
    }

    // The game may have a bundle file open while it runs; replacing or deleting it from underneath the running
    // process is unverified and not worth the risk, so the app asks the user to close it first instead (see
    // rule-never-stop-azur-lane-from-the-app: the app itself must never stop the game).
    // Left to each caller (InstallAsync/UninstallAsync) to wrap a failed check into its own exception type; this
    // method only knows there is a check to make, not which operation it is being made for.
    private async Task EnsureGameIsNotRunningAsync(CancellationToken cancellationToken)
    {
        if (await _gameProcessChecker.IsGameRunningAsync(cancellationToken))
            throw new RequiresAzurLaneClosedException();
    }

    private async Task WriteFilesAsync(Mod mod, CancellationToken cancellationToken)
    {
        List<string> writtenPaths = [];

        try
        {
            foreach (string directory in mod.Files.Select(file => GetParentDirectory(GetGamePath(file))).Distinct())
                await _fileWriter.CreateDirectoryAsync(directory, cancellationToken);

            foreach (ModFile file in mod.Files)
            {
                string gamePath = GetGamePath(file);
                await using (FileStream source = File.OpenRead(_localModStorageService.GetFilePath(mod, file)))
                    await _fileWriter.WriteAsync(gamePath, source, cancellationToken);

                writtenPaths.Add(file.TargetPath);

                if (!string.Equals(await HashGameFileAsync(gamePath, cancellationToken), file.ContentHash, StringComparison.OrdinalIgnoreCase))
                    throw new ModInstallFailedException(mod);
            }
        }
        catch (Exception exception) when (exception is AzurLaneFileAccessException or IOException or ModInstallFailedException or OperationCanceledException)
        {
            await CleanUpAfterFailedInstallAsync(mod, writtenPaths);

            if (exception is OperationCanceledException or ModInstallFailedException)
                throw;

            throw new ModInstallFailedException(mod, exception);
        }
    }

    // What the failed attempt wrote is deleted again (the game repairs what it replaced). When even that fails, some files of the
    // mod may still be in the game.
    private async Task CleanUpAfterFailedInstallAsync(Mod mod, List<string> writtenPaths)
    {
        Report(mod.Id, ModInstallActivity.CleaningUp);

        try
        {
            foreach (string targetPath in writtenPaths)
                await _fileWriter.DeleteAsync(GetGamePath(targetPath));

            await SetStateAsync(mod.Id, ModInstallStatus.NotInstalled);
        }
        catch (AzurLaneFileAccessException)
        {
            await SetStateAsync(mod.Id, ModInstallStatus.BrokenInstall);
        }
    }

    private async Task DeleteFilesAsync(Mod mod, CancellationToken cancellationToken)
    {
        foreach (ModFile file in mod.Files)
            await _fileWriter.DeleteAsync(GetGamePath(file), cancellationToken: cancellationToken);
    }

    // A file counts as intact when it has the mod's size and hash. The size comes from the directory listing, so most changed
    // files are found without reading them.
    private async Task<bool> IsIntactAsync(Mod mod, CancellationToken cancellationToken)
    {
        Dictionary<string, IReadOnlyList<AzurLaneFileEntry>> listings = [];

        foreach (ModFile file in mod.Files)
        {
            string gamePath = GetGamePath(file);
            string directory = GetParentDirectory(gamePath);

            if (!listings.TryGetValue(directory, out IReadOnlyList<AzurLaneFileEntry>? entries))
            {
                entries = await ListOrEmptyAsync(directory, cancellationToken);
                listings[directory] = entries;
            }

            string fileName = gamePath[(gamePath.LastIndexOf('/') + 1)..];
            AzurLaneFileEntry? entry = entries.FirstOrDefault(candidate => candidate.Name == fileName && !candidate.IsDirectory);
            if (entry is null || entry.Length != file.ContentLength)
                return false;

            if (!string.Equals(await HashGameFileAsync(gamePath, cancellationToken), file.ContentHash, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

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

    private async Task<string> HashGameFileAsync(string gamePath, CancellationToken cancellationToken)
    {
        await using Stream stream = await _fileReader.OpenReadAsync(gamePath, cancellationToken);

        return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken)).ToLowerInvariant();
    }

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

    private void Report(Guid modId, ModInstallActivity activity = ModInstallActivity.None) =>
        _eventBus.Publish(new ModInstallProgressChanged(modId, activity));
}
