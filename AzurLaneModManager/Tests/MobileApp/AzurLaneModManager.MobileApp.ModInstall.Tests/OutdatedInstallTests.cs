using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// An installed mod that was edited on the Api since, and synced: the game still has the version that was installed.
/// </summary>
public sealed class OutdatedInstallTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";
    private const string ThirdPath = "AssetBundles/shipyardicon/test_1";

    [Fact]
    public async Task AModWhoseFilesChangedSinceItsInstallIsOutdated()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);

        Mod edited = await fixture.EditModAsync(mod, "Version 2", [FirstPath, SecondPath]);

        Assert.NotNull(edited.InstallState);
        Assert.True(edited.InstallState.IsOutdatedFor(edited.Files));
    }

    [Fact]
    public async Task AModWhoseFilesStayedTheSameIsNotOutdated()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);

        Mod edited = await fixture.EditModAsync(mod, "Mod", [FirstPath]);

        Assert.NotNull(edited.InstallState);
        Assert.False(edited.InstallState.IsOutdatedFor(edited.Files));
    }

    // The game still has the version that was installed, so the check finds it intact.
    [Fact]
    public async Task TheCheckKeepsAnOutdatedModInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        await fixture.EditModAsync(mod, "Version 2", [FirstPath]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task InstallingAgainWritesTheNewVersionAndTakesOutWhatItNoLongerHas()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        await fixture.EditModAsync(mod, "Version 2", [FirstPath]);

        await fixture.InstallAsync(mod);

        Mod installed = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallerFixture.ContentOf("Version 2", FirstPath), fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(FirstPath)));
        Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(SecondPath)));
        Assert.NotNull(installed.InstallState);
        Assert.Equal(ModInstallStatus.Installed, installed.InstallState.Status);
        Assert.False(installed.InstallState.IsOutdatedFor(installed.Files));
    }

    // The earlier version is no longer on the phone to put back, so its files go too.
    [Fact]
    public async Task AFailedUpdateTakesOutBothVersions()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        await fixture.EditModAsync(mod, "Version 2", [FirstPath, ThirdPath]);
        fixture.GameFiles.FailWritesTo(ModInstallerFixture.GamePath(ThirdPath));

        await Assert.ThrowsAsync<ModInstallFailedException>(() => fixture.InstallAsync(mod));

        Mod failed = await fixture.GetModAsync(mod.Id);
        Assert.All([FirstPath, SecondPath, ThirdPath], path => Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(path))));
        Assert.NotNull(failed.InstallState);
        Assert.Equal(ModInstallStatus.NotInstalled, failed.InstallState.Status);
        Assert.Empty(failed.InstallState.Files);
    }

    // What could not be deleted stays recorded, so a later uninstall still finds it.
    [Fact]
    public async Task AFailedUpdateThatCannotCleanUpLeavesEverythingForTheUninstall()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        await fixture.InstallAsync(mod);
        await fixture.EditModAsync(mod, "Version 2", [FirstPath, ThirdPath]);
        fixture.GameFiles.FailWritesTo(ModInstallerFixture.GamePath(ThirdPath));
        fixture.GameFiles.FailDeletesOf(ModInstallerFixture.GamePath(FirstPath));

        await Assert.ThrowsAsync<ModInstallFailedException>(() => fixture.InstallAsync(mod));
        ModInstallStatus statusAfterFailure = await fixture.GetStatusAsync(mod);
        fixture.GameFiles.ClearFailures();
        await fixture.UninstallAsync(mod);

        Assert.Equal(ModInstallStatus.BrokenInstall, statusAfterFailure);
        Assert.All([FirstPath, SecondPath, ThirdPath], path => Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(path))));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task UninstallingTakesOutWhatTheInstallWrote()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        await fixture.EditModAsync(mod, "Version 2", [SecondPath]);

        await fixture.UninstallAsync(mod);

        Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(FirstPath)));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    // The game still has the installed version's file at that path, whatever the mod has now.
    [Fact]
    public async Task AnOutdatedModConflictsByWhatItsInstallWrote()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod installed = await fixture.AddModAsync("Installed", [SecondPath]);
        await fixture.InstallAsync(installed);
        await fixture.EditModAsync(installed, "Version 2", [FirstPath]);
        Mod other = await fixture.AddModAsync("Other", [SecondPath]);

        IReadOnlyList<Mod> conflicts = await fixture.ModInstaller.FindConflictsAsync(other, TestContext.Current.CancellationToken);

        Assert.Equal([installed.Id], conflicts.Select(conflict => conflict.Id));
    }
}
