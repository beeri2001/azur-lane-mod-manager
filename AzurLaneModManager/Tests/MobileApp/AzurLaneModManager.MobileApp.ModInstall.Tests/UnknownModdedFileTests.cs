using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

/// <summary>
/// An install asks first before it overwrites a modded file no library mod has: uninstalling the mod later deletes the file, and the modded file is lost.
/// What is not the game's own is told by the game's hash lists, by size: a path they do not name, or name with another size.
/// </summary>
public sealed class UnknownModdedFileTests
{
    private const string FirstPath = "AssetBundles/painting/test_1";
    private const string SecondPath = "AssetBundles/paintingface/test_1";
    private static readonly byte[] GameOwnContent = [1, 2, 3];
    private static readonly byte[] ModdedContent = [9, 9, 9, 9, 9];

    [Fact]
    public async Task AFileOfAnotherSizeThanTheGamesOwnIsAnUnknownModdedFile()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent), (SecondPath, GameOwnContent)]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), ModdedContent);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(SecondPath), GameOwnContent);

        IReadOnlyList<string> unknownFiles = await fixture.ModInstaller.FindUnknownModdedFilesAsync(mod, TestContext.Current.CancellationToken);

        Assert.Equal([FirstPath], unknownFiles);
    }

    [Fact]
    public async Task AFileTheHashListsDoNotNameIsAnUnknownModdedFile()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.SetGameHashList([(SecondPath, GameOwnContent)]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), GameOwnContent);

        IReadOnlyList<string> unknownFiles = await fixture.ModInstaller.FindUnknownModdedFilesAsync(mod, TestContext.Current.CancellationToken);

        Assert.Equal([FirstPath], unknownFiles);
    }

    [Fact]
    public async Task APathWithNoFileIsNoProblem()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent)]);

        IReadOnlyList<string> unknownFiles = await fixture.ModInstaller.FindUnknownModdedFilesAsync(mod, TestContext.Current.CancellationToken);

        Assert.Empty(unknownFiles);
    }

    [Fact]
    public async Task AFileAnInstalledModHoldsIsLeftToTheOverlapCheck()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod installed = await fixture.AddModAsync("Installed", [FirstPath]);
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent)]);
        await fixture.InstallAsync(installed);

        IReadOnlyList<string> unknownFiles = await fixture.ModInstaller.FindUnknownModdedFilesAsync(await fixture.GetModAsync(mod.Id), TestContext.Current.CancellationToken);

        Assert.Empty(unknownFiles);
    }

    [Fact]
    public async Task TheModsOwnInstalledFilesAreNoProblem()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent)]);
        await fixture.InstallAsync(mod);

        IReadOnlyList<string> unknownFiles = await fixture.ModInstaller.FindUnknownModdedFilesAsync(await fixture.GetModAsync(mod.Id), TestContext.Current.CancellationToken);

        Assert.Empty(unknownFiles);
    }

    [Fact]
    public async Task WithoutHashListsNoFileCountsAsAnUnknownModdedFile()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), ModdedContent);

        IReadOnlyList<string> unknownFiles = await fixture.ModInstaller.FindUnknownModdedFilesAsync(mod, TestContext.Current.CancellationToken);

        Assert.Empty(unknownFiles);
    }

    [Fact]
    public async Task AnInstallOverAnUnknownModdedFileIsRefusedAndNamesIt()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent)]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), ModdedContent);

        ModConflictException exception = await Assert.ThrowsAsync<ModConflictException>(() => fixture.InstallAsync(mod));

        Assert.Empty(exception.Conflicts);
        Assert.Equal([FirstPath], exception.UnknownModdedFiles);
        Assert.Equal(ModdedContent, fixture.GameFiles.GetFile(ModInstallerFixture.GamePath(FirstPath)));
        Assert.Equal(ModInstallStatus.NotInstalled, await fixture.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AnInstallOverAnOverlapAndAnUnknownModdedFileNamesBoth()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod installed = await fixture.AddModAsync("Installed", [FirstPath]);
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath, SecondPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent), (SecondPath, GameOwnContent)]);
        await fixture.InstallAsync(installed);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(SecondPath), ModdedContent);

        ModConflictException exception = await Assert.ThrowsAsync<ModConflictException>(() => fixture.InstallAsync(mod));

        Assert.Equal(installed.Id, Assert.Single(exception.Conflicts).Id);
        Assert.Equal([SecondPath], exception.UnknownModdedFiles);
    }

    [Fact]
    public async Task AnInstallAllowedToReplaceOverwritesTheUnknownModdedFile()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent)]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), ModdedContent);

        await fixture.InstallAsync(mod, replaceConflicts: true);

        Assert.Equal(ModInstallStatus.Installed, await fixture.GetStatusAsync(mod));
        Assert.True(fixture.IsInGame(mod));
    }

    [Fact]
    public async Task TheCheckSaysWhenTheGameFilesCannotBeReached()
    {
        await using ModInstallerFixture fixture = new ModInstallerFixture();
        Mod mod = await fixture.AddModAsync("Mod", [FirstPath]);
        fixture.SetGameHashList([(FirstPath, GameOwnContent)]);
        fixture.GameFiles.SetFile(ModInstallerFixture.GamePath(FirstPath), ModdedContent);
        fixture.GameFiles.IsUnavailable = true;

        await Assert.ThrowsAsync<AzurLaneFileAccessUnavailableException>(() => fixture.ModInstaller.FindUnknownModdedFilesAsync(mod, TestContext.Current.CancellationToken));
    }
}
