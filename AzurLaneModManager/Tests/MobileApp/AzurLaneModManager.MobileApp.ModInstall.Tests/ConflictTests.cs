using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// Two mods conflict when they replace the same game file.
/// A conflicting install is refused, or, when the user agreed, replaces the installed mod (decided 2026-09-26).
/// </summary>
public sealed class ConflictTests
{
    private const string SharedPath = "AssetBundles/painting/shared_1";
    private const string OnlyFirstPath = "AssetBundles/paintingface/first_1";
    private const string OnlySecondPath = "AssetBundles/shipyardicon/second_1";

    [Fact]
    public async Task FindsTheInstalledModsThatReplaceTheSameGameFile()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod installed = await fixture.AddModAsync("Installed", [SharedPath]);
        Mod broken = await fixture.AddModAsync("Broken", [SharedPath]);
        await fixture.AddModAsync("Not installed", [SharedPath]);
        await fixture.AddModAsync("Elsewhere", [OnlySecondPath]);
        Mod mod = await fixture.AddModAsync("Mod", [SharedPath, OnlyFirstPath]);
        await fixture.SetStatusAsync(installed, ModInstallStatus.Installed);
        await fixture.SetStatusAsync(broken, ModInstallStatus.BrokenInstall);
        await fixture.SetStatusAsync(mod, ModInstallStatus.Installed);

        IReadOnlyList<Mod> conflicts = await fixture.ModInstaller.FindConflictsAsync(await fixture.GetModAsync(mod.Id), TestContext.Current.CancellationToken);

        Assert.Equal(["Broken", "Installed"], conflicts.Select(conflict => conflict.Name).Order());
    }

    [Fact]
    public async Task RefusesAnInstallThatOverlapsAnInstalledModUnlessAllowed()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [SharedPath, OnlyFirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SharedPath, OnlySecondPath]);
        await fixture.InstallAsync(first);

        ModConflictException exception = await Assert.ThrowsAsync<ModConflictException>(() => fixture.InstallAsync(second));

        Assert.Equal(first.Id, Assert.Single(exception.Conflicts).Id);
        Assert.True(fixture.IsInGame(first));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(first));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(second));
    }

    [Fact]
    public async Task ReplacesTheOverlappingModWhenAllowed()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [SharedPath, OnlyFirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SharedPath, OnlySecondPath]);
        await fixture.InstallAsync(first);

        await fixture.InstallAsync(second, replaceConflicts: true);

        // The first mod's own file is gone, and the shared file is the second mod's now.
        Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(OnlyFirstPath)));
        Assert.True(fixture.IsInGame(second));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(first));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(second));
    }

    [Fact]
    public async Task AReplaceThatCannotRemoveTheOverlappingModLeavesTheNewModAsItWas()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [SharedPath, OnlyFirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SharedPath, OnlySecondPath]);
        await fixture.InstallAsync(first);
        fixture.GameFiles.FailDeletesOf(ModInstallerFixture.GamePath(OnlyFirstPath));

        ModUninstallFailedException exception = await Assert.ThrowsAsync<ModUninstallFailedException>(() => fixture.InstallAsync(second, replaceConflicts: true));

        Assert.Equal(first.Id, exception.Mod.Id);
        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(first));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(second));
        Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(OnlySecondPath)));
    }

    [Fact]
    public async Task AReplaceThatCannotReachTheGameFilesPassesThatOnAndLeavesTheNewModAsItWas()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [SharedPath, OnlyFirstPath]);
        Mod second = await fixture.AddModAsync("Second", [SharedPath, OnlySecondPath]);
        await fixture.InstallAsync(first);
        fixture.GameFiles.IsUnavailable = true;

        await Assert.ThrowsAsync<AzurLaneFileAccessUnavailableException>(() => fixture.InstallAsync(second, replaceConflicts: true));

        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(first));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(second));
    }

    [Fact]
    public async Task AModDoesNotConflictWithItself()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [SharedPath]);
        await fixture.InstallAsync(mod);

        await fixture.InstallAsync(mod);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }
}
