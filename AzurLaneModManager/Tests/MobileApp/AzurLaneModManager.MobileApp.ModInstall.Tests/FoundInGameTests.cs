using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress.Snapshots;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// The check the library runs when it opens also finds the library mods that are in the game although the app did not install them: copied in by hand, or
///  installed before the app's data was cleared.
/// </summary>
public sealed class FoundInGameTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";

    [Fact]
    public async Task AModWhoseFilesAreAllInTheGameBecomesInstalled()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);
        fixture.PutInGame("Mod", SecondPath);

        InstalledModsCheckResult result = await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(InstalledModsCheckResult.Checked, result);
        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.Installed, current.InstallState?.Status);
        Assert.Equal([FirstPath, SecondPath], current.InstallState!.Files.Select(file => file.TargetPath).Order());
    }

    [Fact]
    public async Task AModWithOnlySomeOfItsFilesInTheGameIsABrokenInstallThatHoldsOnlyThose()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.BrokenInstall, current.InstallState?.Status);
        Assert.Equal(FirstPath, Assert.Single(current.InstallState!.Files).TargetPath);
    }

    [Fact]
    public async Task UninstallingAFoundModDeletesOnlyTheFilesThatMatched()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(SecondPath), [1, 2, 3]);
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        await fixture.UninstallAsync(mod);

        Assert.Null(fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(FirstPath)));
        Assert.Equal([1, 2, 3], fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(SecondPath)));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AFileOfTheSameSizeWithOtherContentDoesNotMatch()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), new byte[ModInstallerFixture.ContentOf("Mod", FirstPath).Length]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AModThatIsNoLongerAppliedIsInstalledAgainWhenItsFilesAreBack()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        await fixture.InstallAsync(mod);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), [1, 2, 3]);
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);
        Assert.Equal(ModInstallStatus.NoLongerApplied, await fixture.GetStatusAsync(mod));

        fixture.PutInGame("Mod", FirstPath);
        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AModWhoseFilesAreNotOnThePhoneYetIsFoundToo()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath], isSynced: false);
        fixture.PutInGame("Mod", FirstPath);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task TwoModsWithTheSameFileBothMatch()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod first = await fixture.AddModAsync("First", [FirstPath]);
        Mod second = await fixture.AddModAsync("Second", [FirstPath]);
        // The second mod's file becomes the same as the first's.
        await fixture.EditModAsync(second, "First", [FirstPath]);
        fixture.PutInGame("First", FirstPath);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(first));
        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(second));
    }

    [Fact]
    public async Task AModWhoseOnlyMatchingFileIsTheGamesOwnIsNotFound()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);
        fixture.SetGameHashList([(FirstPath, ModInstallerFixture.ContentOf("Mod", FirstPath))]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AModWithAllItsFilesInTheGameIsInstalledAlsoWhenSomeAreTheGamesOwn()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.PutInGame("Mod", FirstPath);
        fixture.PutInGame("Mod", SecondPath);
        fixture.SetGameHashList([(FirstPath, ModInstallerFixture.ContentOf("Mod", FirstPath))]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Mod current = await fixture.GetModAsync(mod.Id);
        Assert.Equal(ModInstallStatus.Installed, current.InstallState?.Status);
        Assert.Equal(2, current.InstallState!.Files.Count);
    }

    [Fact]
    public async Task AMatchingFileTheHashListsNameWithOtherContentCounts()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.PutInGame("Mod", FirstPath);
        fixture.SetGameHashList([(FirstPath, [1, 2, 3])]);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task TheCheckPlansAStepForAModWithAFileOfTheRightSize()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod found = await fixture.AddModAsync("Found", [FirstPath]);
        await fixture.AddModAsync("Not in the game", [SecondPath]);
        fixture.PutInGame("Found", FirstPath);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        IEnumerable<ProgressSnapshot> query =
            from snapshot in fixture.ProgressSnapshots
            where snapshot.Kind is ModInstallProgressKind.VerifyInstalled
            select snapshot;

        ProgressSnapshot last = query.Last();
        Assert.Equal(1, last.TotalCount);
        Assert.Equal(1, last.DoneCount);
        Assert.Equal(found.Id, Assert.Single(last.Steps).ModId);
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task AFoundModsNewStateIsPublishedBeforeItsCheckIsReportedDone()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod found = await fixture.AddModAsync("Found", [FirstPath]);
        fixture.PutInGame("Found", FirstPath);
        Lock eventLock = new Lock();
        List<AppEvent> events = [];
        fixture.EventBus.Subscribe<ModInstallStateChanged>(Record, EventDelivery.OnPublishingThread);
        fixture.EventBus.Subscribe<ModInstallProgressChanged>(Record, EventDelivery.OnPublishingThread);

        await fixture.ModInstaller.VerifyInstalledAsync(TestContext.Current.CancellationToken);

        // The library lets a card be tapped again once its check is done, so by then the card must be able to know the mod's new state.
        int stateChanged = events.FindIndex(appEvent => appEvent is ModInstallStateChanged change && change.ModId == found.Id);
        int done = events.FindIndex(appEvent => appEvent is ModInstallProgressChanged progress && progress.ModId == found.Id && progress.Activity == ModInstallActivity.None);
        Assert.NotEqual(-1, stateChanged);
        Assert.True(stateChanged < done);
        Assert.Empty(fixture.HandlerFailures);

        void Record(AppEvent appEvent)
        {
            lock (eventLock)
                events.Add(appEvent);
        }
    }
}
