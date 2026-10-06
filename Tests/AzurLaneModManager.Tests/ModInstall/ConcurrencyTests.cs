using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.ModInstall;

/// <summary>
/// Only operations on the same mod wait for each other (redesigned 2026-09-27): two different mods install at the same
/// time, and the same mod's operations take turns. Every step is ordered with held writes, never with delays.
/// </summary>
public sealed class ConcurrencyTests
{
    [Fact]
    public async Task TwoDifferentModsInstallAtTheSameTime()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", ["AssetBundles/painting/first_1"]);
        Mod second = await fixture.AddModAsync("Second", ["AssetBundles/painting/second_1"]);
        FakeGameFileSystem.WriteHold hold = fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath("AssetBundles/painting/first_1"));

        Task firstInstall = fixture.InstallAsync(first);
        await hold.Reached;
        await fixture.InstallAsync(second);
        bool firstWasStillRunning = !firstInstall.IsCompleted;
        hold.Release();
        await firstInstall;

        Assert.True(firstWasStillRunning);
        Assert.True(fixture.IsInGame(first));
        Assert.True(fixture.IsInGame(second));
    }

    [Fact]
    public async Task AnotherOperationOnAModThatStaysBusyIsRefused()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", ["AssetBundles/painting/mod_1"]);
        FakeGameFileSystem.WriteHold hold = fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath("AssetBundles/painting/mod_1"));

        Task install = fixture.InstallAsync(mod);
        await hold.Reached;

        // The install keeps the mod's gate the whole time, so the uninstall gives up after the installer's own timeout.
        ModBusyException exception = await Assert.ThrowsAsync<ModBusyException>(() => fixture.UninstallAsync(mod));
        hold.Release();
        await install;

        Assert.Equal(mod.Id, exception.Mod.Id);
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AnotherOperationOnTheSameModWaitsForItsTurn()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", ["AssetBundles/painting/mod_1"]);
        FakeGameFileSystem.WriteHold hold = fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath("AssetBundles/painting/mod_1"));

        Task install = fixture.InstallAsync(mod);
        await hold.Reached;
        Task uninstall = fixture.UninstallAsync(mod);
        hold.Release();
        await install;
        await uninstall;

        // The uninstall ran after the install: had it run in between, the install's write would have come back.
        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task ARemovedModsGateIsForgotten()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", ["AssetBundles/painting/mod_1", "AssetBundles/painting/mod_2"]);
        FakeGameFileSystem.WriteHold hold = fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath("AssetBundles/painting/mod_1"));
        Task install = fixture.InstallAsync(mod);
        await hold.Reached;

        // A sync removed the mod: its gate is dropped, so a new operation on that id no longer waits for the old one.
        fixture.EventBus.Publish(new ModCatalogChanged([], [], [mod]));
        await fixture.UninstallAsync(mod);
        bool installWasStillRunning = !install.IsCompleted;
        hold.Release();
        await install;

        Assert.True(installWasStillRunning);
    }
}
