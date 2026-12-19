using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

public sealed class InstallTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";

    [Fact]
    public async Task WritesEveryFileIntoTheGameAndMarksTheModInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);

        await fixture.InstallAsync(mod);

        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task MarksTheModInstallingWhileItWrites()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        FakeGameFileSystem.OperationHold hold = fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath(FirstPath));

        Task install = fixture.InstallAsync(mod);
        await hold.Reached;
        ModInstallStatus statusWhileWriting = await fixture.GetStatusAsync(mod);
        hold.Release();
        await install;

        Assert.Equal(ModInstallStatus.Installing, statusWhileWriting);
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task InstallsAgainOverItsOwnFilesWhenTheGameChangedThem()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), [1, 2, 3]);
        await fixture.SetStatusAsync(mod, ModInstallStatus.NoLongerApplied);

        await fixture.InstallAsync(mod);

        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task RefusesWhileTheGameIsNotInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.GameLauncher.IsInstalled = false;

        await Assert.ThrowsAsync<RequiresAzurLaneInstalledException>(() => fixture.InstallAsync(mod));

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task RefusesWhileTheGameIsRunning()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.ProcessChecker.IsRunning = true;

        await Assert.ThrowsAsync<RequiresAzurLaneClosedException>(() => fixture.InstallAsync(mod));

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task PassesOnThatTheGameFilesCannotBeReachedWhenItCannotCheckWhetherTheGameRuns()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.ProcessChecker.IsUnavailable = true;

        await Assert.ThrowsAsync<AzurLaneFileAccessUnavailableException>(() => fixture.InstallAsync(mod));

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task PassesOnThatTheGameFilesCannotBeReachedWhenTheyGoWhileWriting()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.GameFiles.IsUnavailable = true;

        await Assert.ThrowsAsync<AzurLaneFileAccessUnavailableException>(() => fixture.InstallAsync(mod));

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task RefusesAModWithAFileThatIsNotOnThePhone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath], isSynced: false);

        ModNotFullySyncedException exception = await Assert.ThrowsAsync<ModNotFullySyncedException>(() => fixture.InstallAsync(mod));

        Assert.Equal(mod.Id, exception.Mod.Id);
        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task RefusesAModWithAFileThatIsOnlyPartlyOnThePhone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        string localPath = fixture.LocalModStorage.GetFilePath(mod, mod.Files[1]);
        File.WriteAllBytes(localPath, [1]);

        await Assert.ThrowsAsync<ModNotFullySyncedException>(() => fixture.InstallAsync(mod));

        Assert.True(fixture.IsNotInGame(mod));
    }

    [Fact]
    public async Task AFileThatDoesNotMatchItsHashAfterWritingUndoesTheInstall()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.GameFiles.CorruptWritesTo(ModInstallerFixture.GamePath(SecondPath));

        await Assert.ThrowsAsync<ModInstallFailedException>(() => fixture.InstallAsync(mod));

        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
        Assert.Contains(fixture.ProgressEvents, progress => progress.ModId == mod.Id && progress.Activity == ModInstallActivity.CleaningUp);
        Assert.Equal(ModInstallActivity.None, fixture.ProgressEvents.Last(progress => progress.ModId == mod.Id).Activity);
    }

    [Fact]
    public async Task AFailedWriteDeletesWhatWasWrittenAndKeepsTheCause()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.GameFiles.FailWritesTo(ModInstallerFixture.GamePath(SecondPath));

        ModInstallFailedException exception = await Assert.ThrowsAsync<ModInstallFailedException>(() => fixture.InstallAsync(mod));

        Assert.IsType<AzurLaneFileOperationFailedException>(exception.InnerException);
        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AFailedInstallWhoseCleanUpAlsoFailsIsABrokenInstall()
    {
        // The corrupted file is in the game (so the clean-up has to delete it), and deleting it fails.
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.GameFiles.CorruptWritesTo(ModInstallerFixture.GamePath(FirstPath));
        fixture.GameFiles.FailDeletesOf(ModInstallerFixture.GamePath(FirstPath));

        await Assert.ThrowsAsync<ModInstallFailedException>(() => fixture.InstallAsync(mod));

        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task ABrokenInstallCanBeInstalledAgain()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.GameFiles.CorruptWritesTo(ModInstallerFixture.GamePath(FirstPath));
        fixture.GameFiles.FailDeletesOf(ModInstallerFixture.GamePath(FirstPath));
        await Assert.ThrowsAsync<ModInstallFailedException>(() => fixture.InstallAsync(mod));
        Assert.Equal(ModInstallStatus.BrokenInstall, await fixture.GetStatusAsync(mod));
        fixture.GameFiles.ClearFailures();

        await fixture.InstallAsync(mod);

        Assert.True(fixture.IsInGame(mod));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task ACancelledInstallDeletesWhatWasWritten()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        FakeGameFileSystem.OperationHold hold = fixture.GameFiles.HoldNextWriteTo(ModInstallerFixture.GamePath(SecondPath));
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        Task install = fixture.ModInstaller.InstallAsync(await fixture.GetModAsync(mod.Id), ModInstallReplacement.Nothing, cancellation.Token);
        await hold.Reached;
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => install);
        Assert.True(fixture.IsNotInGame(mod));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }
}
