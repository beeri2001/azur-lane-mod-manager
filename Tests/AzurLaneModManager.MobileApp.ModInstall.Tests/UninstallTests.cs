using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Tests.Support;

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
    public async Task FailsWithTheCauseWhenItCannotCheckWhetherTheGameRuns()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.ProcessChecker.IsUnavailable = true;

        ModUninstallFailedException exception = await Assert.ThrowsAsync<ModUninstallFailedException>(() => fixture.UninstallAsync(mod));

        Assert.IsType<AzurLaneFileAccessUnavailableException>(exception.InnerException);
        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }
}
