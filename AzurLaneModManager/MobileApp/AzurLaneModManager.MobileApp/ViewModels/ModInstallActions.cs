using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// Installing and uninstalling a mod as the user asks for it, the same from a card of the library and from the mod's
/// details: what stops it comes back as a <see cref="ModInstallProblem"/> for the caller to show, and when the game's
/// files cannot be reached the Shizuku form opens instead. Nothing is repeated afterwards: the user asks again.
/// </summary>
public sealed class ModInstallActions
{
    private readonly ModInstaller _modInstaller;
    private readonly IShizukuFormLauncher _shizukuFormLauncher;

    public ModInstallActions(ModInstaller modInstaller, IShizukuFormLauncher shizukuFormLauncher)
    {
        _modInstaller = modInstaller;
        _shizukuFormLauncher = shizukuFormLauncher;
    }

    /// <summary>
    /// Swap the mod between installed and not installed, with no question asked. A mod that is not fully on the phone,
    /// or that replaces the same game files as an installed mod, is not installed: that comes back as the problem.
    /// </summary>
    public async Task<ModInstallResult> ToggleAsync(ModListItem item)
    {
        ModInstallStatus status = item.Mod.InstallState?.Status ?? ModInstallStatus.NotInstalled;

        if (status is ModInstallStatus.Installing or ModInstallStatus.Uninstalling)
            return new ModInstallResult(isDone: false, problem: null);

        if (status == ModInstallStatus.Installed)
            return await RunAsync(UninstallAsync);

        if (!item.IsFullySynced)
            return new ModInstallResult(isDone: false, new ModInstallProblem(DisplayableText.ModList.NotFullySyncedProblem, []));

        IReadOnlyList<Mod> conflicts = await _modInstaller.FindConflictsAsync(item.Mod);
        if (conflicts.Count > 0)
        {
            string names = DisplayableText.Common.QuotedNames(conflicts.Select(conflict => conflict.Name));

            return new ModInstallResult(isDone: false, new ModInstallProblem(DisplayableText.ModList.ConflictProblem(item.Mod.Name, names, conflicts.Count), conflicts));
        }

        return await RunAsync(InstallAsync);

        Task UninstallAsync() =>
            _modInstaller.UninstallAsync(item.Mod);

        Task InstallAsync() =>
            _modInstaller.InstallAsync(item.Mod, replaceConflicts: false);
    }

    /// <summary>
    /// Uninstall the installed mods that are in the way and install this one.
    /// </summary>
    public Task<ModInstallResult> ReplaceAndInstallAsync(ModListItem item)
    {
        return RunAsync(InstallAsync);

        Task InstallAsync() =>
            _modInstaller.InstallAsync(item.Mod, replaceConflicts: true);
    }

    private async Task<ModInstallResult> RunAsync(Func<Task> action)
    {
        try
        {
            await action();

            return new ModInstallResult(isDone: true, problem: null);
        }
        catch (Exception exception) when (exception.IsGameFileAccessUnavailable())
        {
            await _shizukuFormLauncher.ShowAsync();

            return new ModInstallResult(isDone: false, problem: null);
        }
        catch (Exception exception) when (exception is ModConflictException or ModBusyException or ModNotFullySyncedException
            or ModInstallFailedException or ModUninstallFailedException or RequiresAzurLaneInstalledException or RequiresAzurLaneClosedException)
        {
            IReadOnlyList<Mod> conflicts = exception is ModConflictException conflictException ? conflictException.Conflicts : [];

            return new ModInstallResult(isDone: false, new ModInstallProblem(ModInstallExceptionMessages.Map.Describe(exception), conflicts));
        }
    }
}
