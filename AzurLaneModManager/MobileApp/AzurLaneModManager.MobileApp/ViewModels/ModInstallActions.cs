using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// Installing and uninstalling a mod as the user asks for it, the same from a card of the library and from the mod's details: what stops it comes back as a
///  <see cref="ModInstallProblem"/> for the caller to show.
/// When the game's files cannot be reached, the <see cref="AzurLaneFileAccessUnavailableException"/> passes through, and the command that started the action opens
///  the Shizuku form for it (see <see cref="Services.GameFileAccessFailureHandler"/>).
/// Nothing is repeated afterwards: the user asks again.
/// </summary>
public sealed class ModInstallActions
{
    private readonly ModInstaller _modInstaller;

    public ModInstallActions(ModInstaller modInstaller)
    {
        _modInstaller = modInstaller;
    }

    /// <summary>
    /// Swap the mod between installed and not installed, with no question asked; an installed mod that changed since (<see cref="ModListStatus.InstalledOutdated"/>) is
    ///  installed again instead, as its newer version.
    /// A mod the mod server no longer has (<see cref="ModListStatus.DeletedOnModServer"/>) is uninstalled, whatever its state.
    /// A mod that is not fully on the phone, or that replaces the same game files as an installed mod, is not installed: that comes back as the problem.
    /// </summary>
    public async Task<ModInstallResult> ToggleAsync(ModListItem item)
    {
        ModInstallStatus status = item.Mod.InstallState?.Status ?? ModInstallStatus.NotInstalled;

        if (status is ModInstallStatus.Installing or ModInstallStatus.Uninstalling)
            return new ModInstallResult(isDone: false, problem: null);

        if (status == ModInstallStatus.Installed && item.Status != ModListStatus.InstalledOutdated)
            return await UninstallAsync(item);

        if (item.Status == ModListStatus.DeletedOnModServer)
            return await UninstallAsync(item);

        return await InstallAsync(item);
    }

    /// <summary>
    /// Install the mod, or install it again as its newer version.
    /// A mod that is not fully on the phone, or that replaces the same game files as an installed mod or modded game files no library mod has, is not installed: that
    ///  comes back as the problem.
    /// </summary>
    public async Task<ModInstallResult> InstallAsync(ModListItem item)
    {
        if (!item.IsFullySynced)
            return new ModInstallResult(isDone: false, new ModInstallProblem(DisplayableText.ModList.NotFullySyncedProblem, [], []));

        IReadOnlyList<Mod> conflicts = await _modInstaller.FindConflictsAsync(item.Mod);
        IReadOnlyList<string> unknownModdedFiles;
        try
        {
            // It reads and parses the game's hash lists, which takes a moment.
            unknownModdedFiles = await Task.Run(() => _modInstaller.FindUnknownModdedFilesAsync(item.Mod));
        }
        catch (ModInstallFailedException exception)
        {
            return new ModInstallResult(isDone: false, new ModInstallProblem(ModInstallExceptionMessages.Map.Describe(exception), [], []));
        }

        if (conflicts.Count > 0 || unknownModdedFiles.Count > 0)
        {
            string text = ModInstallExceptionMessages.DescribeInTheWay(item.Mod.Name, conflicts, unknownModdedFiles);

            return new ModInstallResult(isDone: false, new ModInstallProblem(text, conflicts, unknownModdedFiles));
        }

        return await RunAsync(InstallModAsync);

        Task InstallModAsync() =>
            _modInstaller.InstallAsync(item.Mod, ModInstallReplacement.Nothing);
    }

    /// <summary>
    /// Take the mod's files out of the game.
    /// </summary>
    public Task<ModInstallResult> UninstallAsync(ModListItem item)
    {
        return RunAsync(UninstallModAsync);

        Task UninstallModAsync() =>
            _modInstaller.UninstallAsync(item.Mod);
    }

    /// <summary>
    /// Uninstall the installed mods that are in the way, and install this one over the modded game files no library mod has.
    /// </summary>
    public Task<ModInstallResult> ReplaceAndInstallAsync(ModListItem item)
    {
        return RunAsync(InstallAsync);

        Task InstallAsync() =>
            _modInstaller.InstallAsync(item.Mod, ModInstallReplacement.InstalledModsAndUnknownModdedFiles);
    }

    private async Task<ModInstallResult> RunAsync(Func<Task> action)
    {
        try
        {
            await action();

            return new ModInstallResult(isDone: true, problem: null);
        }
        catch (Exception exception) when (exception is ModConflictException or ModBusyException or ModNotFullySyncedException
            or ModInstallFailedException or ModUninstallFailedException or RequiresAzurLaneInstalledException or RequiresAzurLaneClosedException)
        {
            ModConflictException? inTheWay = exception as ModConflictException;
            IReadOnlyList<Mod> conflicts = inTheWay?.Conflicts ?? [];
            IReadOnlyList<string> unknownModdedFiles = inTheWay?.UnknownModdedFiles ?? [];

            return new ModInstallResult(isDone: false, new ModInstallProblem(ModInstallExceptionMessages.Map.Describe(exception), conflicts, unknownModdedFiles));
        }
    }
}
