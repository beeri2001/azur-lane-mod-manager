using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The display text for every exception <see cref="ModInstaller"/> can throw, kept in one place instead of inside the exceptions themselves (see
///  <see cref="ExceptionMessages"/>).
/// </summary>
public static class ModInstallExceptionMessages
{
    public static readonly ExceptionMessages Map = new ExceptionMessages(DisplayableText.ModInstall.Unexpected)
        .Add<RequiresAzurLaneInstalledException>(DisplayableText.ModInstall.AzurLaneNotInstalled)
        .Add<RequiresAzurLaneClosedException>   (DisplayableText.ModInstall.AzurLaneRunning)
        .Add<ModConflictException>              (exception => DisplayableText.ModInstall.Conflict(exception.Mod.Name, DescribeNames(exception.Conflicts)))
        .Add<ModBusyException>                  (exception => DisplayableText.ModInstall.Busy(exception.Mod.Name))
        .Add<ModNotFullySyncedException>        (exception => DisplayableText.ModInstall.NotFullySynced(exception.Mod.Name))
        .Add<ModInstallFailedException>         (exception => DisplayableText.ModInstall.InstallFailed(exception.Mod.Name))
        .Add<ModUninstallFailedException>       (exception => DisplayableText.ModInstall.UninstallFailed(exception.Mod.Name));

    private static string DescribeNames(IReadOnlyList<Mod> mods) =>
        DisplayableText.Common.QuotedNames(mods.Select(mod => mod.Name));
}
