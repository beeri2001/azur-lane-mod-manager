using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

public sealed class UninstallTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";

    [Fact]
    public async Task DeletesEveryFileFromTheGameAndMarksTheModNotInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);

        await fixture.UninstallAsync(mod);

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task SucceedsWhenTheFilesAreAlreadyGone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.RemoveFile(ModInstallerFixture.GamePath(FirstPath));

        await fixture.UninstallAsync(mod);

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AFailedDeleteLeavesABrokenInstallThatCanBeUninstalledAgain()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.FailDeletesOf(ModInstallerFixture.GamePath(SecondPath));

        ModUninstallFailedException exception = await Assert.ThrowsAsync<ModUninstallFailedException>(() => fixture.UninstallAsync(mod));
        ModInstallStatus statusAfterFailure = await fixture.GetStatusAsync(mod);
        fixture.GameFiles.ClearFailures();
        await fixture.UninstallAsync(mod);

        Assert.IsType<AzurLaneFileOperationFailedException>(exception.InnerException);
        Assert.Equal(ModInstallStatus.BrokenInstall, statusAfterFailure);
        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task RefusesWhileTheGameIsNotInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameLauncher.IsInstalled = false;

        await Assert.ThrowsAsync<RequiresAzurLaneInstalledException>(() => fixture.UninstallAsync(mod));

        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task RefusesWhileTheGameIsRunning()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.ProcessChecker.IsRunning = true;

        await Assert.ThrowsAsync<RequiresAzurLaneClosedException>(() => fixture.UninstallAsync(mod));

        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task PassesOnThatTheGameFilesCannotBeReachedWhenItCannotCheckWhetherTheGameRuns()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.ProcessChecker.IsUnavailable = true;

        await Assert.ThrowsAsync<AzurLaneFileAccessUnavailableException>(() => fixture.UninstallAsync(mod));

        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task PassesOnThatTheGameFilesCannotBeReachedWhenTheyGoWhileDeletingAndLeavesABrokenInstall()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.IsUnavailable = true;

        await Assert.ThrowsAsync<AzurLaneFileAccessUnavailableException>(() => fixture.UninstallAsync(mod));

        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task UninstallingAModDeletedOnTheModServerRemovesItFromThePhone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        await fixture.ModCatalogStore.TryMarkDeletedOnModServerAsync(mod.Id, TestContext.Current.CancellationToken);

        await fixture.UninstallAsync(mod);

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Null(await fixture.ModCatalogStore.GetModAsync(mod.Id, TestContext.Current.CancellationToken));
        Assert.False(Directory.Exists(fixture.LocalModStorage.GetModDirectory(mod)));
    }

    [Fact]
    public async Task UninstallingAModDeletedOnTheModServerReportsNoChangeWhileItsFilesAreGoneAndItIsStillInTheCatalog()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        await fixture.ModCatalogStore.TryMarkDeletedOnModServerAsync(mod.Id, TestContext.Current.CancellationToken);
        Lock statusLock = new Lock();
        List<ModInstallStatus?> reportedStatuses = [];
        fixture.EventBus.Subscribe<ModInstallStateChanged>(RecordStatus, EventDelivery.OnPublishingThread);

        await fixture.UninstallAsync(mod);

        // A mod that is reported as "not installed" first would show as one that can be installed, just before it goes.
        Assert.Equal([ModInstallStatus.Uninstalling, null], reportedStatuses);
        Assert.Empty(fixture.HandlerFailures);

        void RecordStatus(ModInstallStateChanged change)
        {
            Mod? current = fixture.ModCatalogStore.GetModAsync(change.ModId).GetAwaiter().GetResult();
            lock (statusLock)
                reportedStatuses.Add(current?.InstallState?.Status);
        }
    }

    [Fact]
    public async Task AFailedUninstallKeepsAModDeletedOnTheModServer()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        await fixture.ModCatalogStore.TryMarkDeletedOnModServerAsync(mod.Id, TestContext.Current.CancellationToken);
        fixture.GameFiles.FailDeletesOf(ModInstallerFixture.GamePath(SecondPath));

        await Assert.ThrowsAsync<ModUninstallFailedException>(() => fixture.UninstallAsync(mod));

        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.BrokenInstall, current.InstallState?.Status);
        Assert.True(current.InstallState?.IsDeletedOnModServer);
        Assert.True(Directory.Exists(fixture.LocalModStorage.GetModDirectory(mod)));
    }

    [Fact]
    public async Task UninstallingAModNoLongerAppliedLeavesTheFileOfAModInstalledSinceAlone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod replaced = await fixture.AddModAsync("Replaced", [FirstPath]);
        Mod installedSince = await fixture.AddModAsync("Installed since", [FirstPath]);
        await fixture.InstallAsync(replaced);
        await fixture.SetStatusAsync(replaced, ModInstallStatus.NoLongerApplied);
        await fixture.InstallAsync(installedSince);
        await fixture.ModCatalogStore.TryMarkDeletedOnModServerAsync(replaced.Id, TestContext.Current.CancellationToken);

        await fixture.UninstallAsync(replaced);

        Assert.True(fixture.IsInGame(installedSince));
        Assert.Null(await fixture.ModCatalogStore.GetModAsync(replaced.Id, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UninstallingAModThatIsNotInstalledDeletesNothingFromTheGame()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod notInstalled = await fixture.AddModAsync("Not installed", [FirstPath]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), [1, 2, 3]);

        await fixture.UninstallAsync(notInstalled);

        Assert.Equal([1, 2, 3], fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(FirstPath)));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(notInstalled));
    }

    [Fact]
    public async Task UninstallingAModThatIsGoneFromTheCatalogDoesNothing()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        Mod stale = await fixture.GetModAsync(mod.Id);
        await fixture.ModCatalogStore.RemoveModAsync(mod.Id, TestContext.Current.CancellationToken);

        await fixture.ModInstaller.UninstallAsync(stale, TestContext.Current.CancellationToken);

        Assert.Null(await fixture.ModCatalogStore.GetModAsync(mod.Id, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AModDeletedOnTheModServerThatAnotherModReplacesIsRemovedFromThePhone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod deleted = await fixture.AddModAsync("Deleted", [FirstPath]);
        Mod replacing = await fixture.AddModAsync("Replacing", [FirstPath]);
        await fixture.InstallAsync(deleted);
        await fixture.ModCatalogStore.TryMarkDeletedOnModServerAsync(deleted.Id, TestContext.Current.CancellationToken);

        await fixture.InstallAsync(replacing, replaceConflicts: true);

        Assert.True(fixture.IsInGame(replacing));
        Assert.Null(await fixture.ModCatalogStore.GetModAsync(deleted.Id, TestContext.Current.CancellationToken));
        Assert.False(Directory.Exists(fixture.LocalModStorage.GetModDirectory(deleted)));
    }
}
