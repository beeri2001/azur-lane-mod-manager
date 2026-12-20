using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.HashLists;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// Installs or uninstalls all mods of a group, one after the other, each as <see cref="ModInstaller"/> does it.
/// A mod that cannot be changed does not stop the others, and what was done before something stops them all stays.
/// The mods are given by id, and each is read again when its turn comes: what happened to it meanwhile counts.
/// </summary>
public sealed class ModGroupInstaller
{
    private readonly ModInstaller _modInstaller;
    private readonly ModCatalogStore _modCatalogStore;
    private readonly IProgressService _progressService;

    public ModGroupInstaller(ModInstaller modInstaller, ModCatalogStore modCatalogStore, IProgressService progressService)
    {
        _modInstaller = modInstaller;
        _modCatalogStore = modCatalogStore;
        _progressService = progressService;
    }

    /// <summary>
    /// Whether installing the group would install <paramref name="mod"/>: it is not installed, or not as it is now.
    /// </summary>
    public bool NeedsInstall(Mod mod) =>
        mod.InstallState is null || mod.InstallState.Status != ModInstallStatus.Installed || mod.InstallState.IsOutdatedFor(mod.Files);

    /// <summary>
    /// Whether uninstalling the group would uninstall <paramref name="mod"/>: some of its files may be in the game.
    /// </summary>
    public bool NeedsUninstall(Mod mod) =>
        mod.InstallState is not null && mod.InstallState.Status != ModInstallStatus.NotInstalled;

    /// <summary>
    /// Install the mods with <paramref name="modIds"/> that are not installed as they are now.
    /// Installed mods that replace the same game files are taken out.
    /// A mod that would overwrite a modded game file no library mod has is skipped, as that file could not be brought back.
    /// </summary>
    /// <exception cref="RequiresAzurLaneInstalledException">Azur Lane is not installed.</exception>
    /// <exception cref="RequiresAzurLaneClosedException">Azur Lane is running.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The game's files cannot be reached (Shizuku is not running or has not allowed the app).</exception>
    public Task<ModGroupInstallResult> InstallAllAsync(IReadOnlyList<Guid> modIds, CancellationToken cancellationToken = default)
    {
        Lazy<Task<GameHashList?>> lazyHashList = _modInstaller.ReadHashListLazily(cancellationToken);

        return ChangeAllAsync(modIds, ModInstallProgressKind.InstallGroup, NeedsInstall, InstallAsync, cancellationToken);

        Task InstallAsync(Mod mod) =>
            _modInstaller.InstallAsStepAsync(mod, ModInstallReplacement.InstalledMods, lazyHashList, cancellationToken);
    }

    /// <summary>
    /// Uninstall the mods with <paramref name="modIds"/> that may have files in the game.
    /// </summary>
    /// <exception cref="RequiresAzurLaneInstalledException">Azur Lane is not installed.</exception>
    /// <exception cref="RequiresAzurLaneClosedException">Azur Lane is running.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The game's files cannot be reached (Shizuku is not running or has not allowed the app).</exception>
    public Task<ModGroupInstallResult> UninstallAllAsync(IReadOnlyList<Guid> modIds, CancellationToken cancellationToken = default)
    {
        return ChangeAllAsync(modIds, ModInstallProgressKind.UninstallGroup, NeedsUninstall, UninstallAsync, cancellationToken);

        Task UninstallAsync(Mod mod) =>
            _modInstaller.UninstallAsStepAsync(mod, cancellationToken);
    }

    private async Task<ModGroupInstallResult> ChangeAllAsync(
        IReadOnlyList<Guid> modIds, ModInstallProgressKind progressKind, Func<Mod, bool> needsChange, Func<Mod, Task> changeAsync, CancellationToken cancellationToken)
    {
        IReadOnlyList<Mod> catalogMods = await _modCatalogStore.GetModsAsync(cancellationToken);
        IEnumerable<Guid> query =
            from mod in catalogMods
            where modIds.Contains(mod.Id)
            where needsChange(mod)
            select mod.Id;

        List<Guid> changedModIds = query.ToList();
        Dictionary<ModOutcome, List<Mod>> modsByOutcome = Enum.GetValues<ModOutcome>().ToDictionary(outcome => outcome, _ => new List<Mod>());

        // Ends on every path, also when something stops them all.
        using ProgressOperation operation = _progressService.StartOperation(progressKind);
        List<ProgressStep> steps = changedModIds.Select(modId => operation.AddStep(modId)).ToList();
        foreach ((Guid modId, ProgressStep step) in changedModIds.Zip(steps))
        {
            step.Start();
            Mod? mod = await _modCatalogStore.GetModAsync(modId, cancellationToken);
            if (mod is not null && needsChange(mod))
            {
                ModOutcome outcome = await TryChangeAsync(mod, changeAsync);
                modsByOutcome[outcome].Add(mod);
            }

            step.Finish();
        }

        return new ModGroupInstallResult(
            modsByOutcome[ModOutcome.Changed], modsByOutcome[ModOutcome.Skipped], modsByOutcome[ModOutcome.NotFullySynced], modsByOutcome[ModOutcome.Failed]);
    }

    // Catches what stops one mod; what would stop every mod passes through.
    private async Task<ModOutcome> TryChangeAsync(Mod mod, Func<Mod, Task> changeAsync)
    {
        try
        {
            await changeAsync(mod);
            return ModOutcome.Changed;
        }
        catch (ModConflictException)
        {
            return ModOutcome.Skipped;
        }
        catch (ModNotFullySyncedException)
        {
            return ModOutcome.NotFullySynced;
        }
        catch (Exception exception) when (exception is ModBusyException or ModInstallFailedException or ModUninstallFailedException)
        {
            return ModOutcome.Failed;
        }
    }

    private enum ModOutcome
    {
        #region Done

        Changed = 10,

        #endregion

        #region Not done

        Skipped = 20,
        NotFullySynced = 21,
        Failed = 22

        #endregion
    }
}
