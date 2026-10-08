using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The display text for every exception <see cref="ModInstaller"/> can throw, kept in one place instead of inside the
/// exceptions themselves (see <see cref="ExceptionMessages"/>).
/// </summary>
public static class ModInstallExceptionMessages
{
    public static readonly ExceptionMessages Map = new ExceptionMessages("Something went wrong. Try again.")
        .Add<RequiresAzurLaneInstalledException>("Azur Lane is not installed.")
        .Add<RequiresAzurLaneClosedException>   ("Close Azur Lane before installing or uninstalling mods.")
        .Add<ModConflictException>              (exception => $"'{exception.Mod.Name}' replaces the same game files as {DescribeNames(exception.Conflicts)}, which must be uninstalled first.")
        .Add<ModBusyException>                  (exception => $"'{exception.Mod.Name}' is already being installed or uninstalled. Try again in a moment.")
        .Add<ModNotFullySyncedException>        (exception => $"'{exception.Mod.Name}' is not completely on this phone yet. Sync the library, then try again.")
        .Add<ModInstallFailedException>         (exception => $"Could not install '{exception.Mod.Name}'.")
        .Add<ModUninstallFailedException>       (exception => $"Could not uninstall '{exception.Mod.Name}'.");

    private static string DescribeNames(IReadOnlyList<Mod> mods) =>
        string.Join(", ", mods.Select(mod => $"'{mod.Name}'"));
}
