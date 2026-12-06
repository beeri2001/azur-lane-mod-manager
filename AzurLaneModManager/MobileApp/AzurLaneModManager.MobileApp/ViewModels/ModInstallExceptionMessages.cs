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
        .Add<ModConflictException>              (exception => DescribeInTheWay(exception.Mod.Name, exception.Conflicts, exception.UnknownModdedFiles))
        .Add<ModBusyException>                  (exception => DisplayableText.ModInstall.Busy(exception.Mod.Name))
        .Add<ModNotFullySyncedException>        (exception => DisplayableText.ModInstall.NotFullySynced(exception.Mod.Name))
        .Add<ModInstallFailedException>         (exception => DisplayableText.ModInstall.InstallFailed(exception.Mod.Name))
        .Add<ModUninstallFailedException>       (exception => DisplayableText.ModInstall.UninstallFailed(exception.Mod.Name));

    /// <summary>
    /// What is in the way of installing a mod: the installed mods that replace the same game files, the modded game files no library mod has, or both.
    /// </summary>
    public static string DescribeInTheWay(string modName, IReadOnlyList<Mod> conflicts, IReadOnlyList<string> unknownModdedFiles) =>
        (conflicts.Count, unknownModdedFiles.Count) switch
        {
            (_, 0) => DisplayableText.ModInstall.Conflict(modName, DescribeNames(conflicts)),
            (0, _) => DisplayableText.ModInstall.UnknownModdedFiles(modName, unknownModdedFiles.Count),
            _ => DisplayableText.ModInstall.ConflictAndUnknownModdedFiles(modName, DescribeNames(conflicts), unknownModdedFiles.Count)
        };

    private static string DescribeNames(IReadOnlyList<Mod> mods) =>
        DisplayableText.Common.QuotedNames(mods.Select(mod => mod.Name));
}
