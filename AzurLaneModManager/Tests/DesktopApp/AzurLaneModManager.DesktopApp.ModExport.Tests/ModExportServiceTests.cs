using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ModExport.Tests;

public sealed class ModExportServiceTests
{
    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public async Task ExportsOneModAsADirectoryOfItsOwnWithItsFilesPreviewAndMetadataFile()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        TestMod testMod = TestMod.Factory.Create("Belfast · Maid", fileCount: 2, preview: TestMod.PngImage);
        Mod mod = await testMod.UploadAndCommitAsync(host);

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [mod], exports.Path, string.Empty);

        string modDirectory = Path.Combine(exports.Path, "Belfast · Maid");
        Assert.Equal(ModExportStatus.Done, summary.Status);
        Assert.Equal(modDirectory, summary.Directory);
        Assert.Equal([modDirectory], Directory.GetFileSystemEntries(exports.Path));
        Assert.Equal(ModExportOutcome.Exported, Assert.Single(summary.Results).Outcome);
        foreach ((string targetPath, byte[] content) in testMod.Files)
            Assert.Equal(content, File.ReadAllBytes(Path.Combine(modDirectory, _modDirectoryLayout.GetRelativeFilePath(targetPath))));
        Assert.Equal(TestMod.PngImage, File.ReadAllBytes(Path.Combine(modDirectory, "preview.png")));
        ModMetadataFileReading reading = new ModMetadataFileReader(_modDirectoryLayout).Read(modDirectory, TestContext.Current.CancellationToken);
        Assert.True(reading.IsValid);
        Assert.Equal(mod.Name, reading.File!.Name);
        Assert.Equal("preview.png", reading.File.Preview);
        Assert.Equal(mod.Files.Count, reading.File.Files.Count);
    }

    [Fact]
    public async Task ExportsTheUnusedFilesIntoTheUnusedDirectoryAndListsThem()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        TestMod testMod = TestMod.Factory.Create("Belfast · Notes", unusedFilePaths: ["notes/readme.txt", "p.png"]);
        Mod mod = await testMod.UploadAndCommitAsync(host);

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [mod], exports.Path, string.Empty);

        string modDirectory = Path.Combine(exports.Path, "Belfast · Notes");
        Assert.Equal(ModExportOutcome.Exported, Assert.Single(summary.Results).Outcome);
        foreach ((string path, byte[] content) in testMod.UnusedFiles)
            Assert.Equal(content, File.ReadAllBytes(Path.Combine(modDirectory, _modDirectoryLayout.GetRelativeUnusedFilePath(path))));
        ModMetadataFileReading reading = new ModMetadataFileReader(_modDirectoryLayout).Read(modDirectory, TestContext.Current.CancellationToken);
        Assert.True(reading.IsValid);
        Assert.Equal(["notes/readme.txt", "p.png"], reading.File!.UnusedFiles.Select(entry => entry.Path));
        Assert.Equal(mod.UnusedFiles.Single(file => file.Path == "p.png").ContentHash, reading.File.UnusedFiles[1].ContentHash);
    }

    [Fact]
    public async Task ExportsSeveralModsAsAModPackOfTheirDirectories()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        Mod first = await TestMod.Factory.Create("Atago").UploadAndCommitAsync(host);
        Mod second = await TestMod.Factory.Create("Takao", preview: TestMod.JpegImage).UploadAndCommitAsync(host);

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [first, second], exports.Path, "Heavy cruisers");

        string packDirectory = Path.Combine(exports.Path, "Heavy cruisers");
        Assert.Equal(packDirectory, summary.Directory);
        Assert.All(summary.Results, result => Assert.Equal(ModExportOutcome.Exported, result.Outcome));
        Assert.Equal(["Atago", "Takao"], GetDirectoryNames(packDirectory));
        Assert.True(File.Exists(Path.Combine(packDirectory, "Takao", "preview.jpg")));
        ModMetadataFileReader reader = new ModMetadataFileReader(_modDirectoryLayout);
        Assert.True(reader.Read(Path.Combine(packDirectory, "Atago"), TestContext.Current.CancellationToken).IsValid);
        Assert.True(reader.Read(Path.Combine(packDirectory, "Takao"), TestContext.Current.CancellationToken).IsValid);
    }

    [Fact]
    public async Task RefusesADirectoryThatExistsAndWritesNothing()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        Mod mod = await TestMod.Factory.Create("Existing").UploadAndCommitAsync(host);
        string existing = Path.Combine(exports.Path, "Existing");
        Directory.CreateDirectory(existing);

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [mod], exports.Path, string.Empty);

        Assert.Equal(ModExportStatus.DirectoryExists, summary.Status);
        Assert.Empty(summary.Results);
        Assert.Empty(Directory.EnumerateFileSystemEntries(existing));
    }

    [Fact]
    public async Task RefusesADestinationThatIsNotThere()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        Mod mod = await TestMod.Factory.Create("Nowhere").UploadAndCommitAsync(host);

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [mod], Path.Combine(exports.Path, "missing"), string.Empty);

        Assert.Equal(ModExportStatus.DirectoryUnwritable, summary.Status);
        Assert.False(Directory.Exists(Path.Combine(exports.Path, "missing")));
    }

    [Fact]
    public async Task AModThatFailsDoesNotStopTheOthersAndLeavesNothingBehind()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        Mod gone = await TestMod.Factory.Create("Gone").UploadAndCommitAsync(host);
        Mod kept = await TestMod.Factory.Create("Kept").UploadAndCommitAsync(host);
        using HttpResponseMessage deleteResponse = await host.SendAsync(new ApiContract.Requests.Mods.DeleteModRequest(gone.Id));

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [gone, kept], exports.Path, "Pack");

        Assert.Equal([ModExportOutcome.Failed, ModExportOutcome.Exported], summary.Results.Select(result => result.Outcome));
        Assert.False(Directory.Exists(Path.Combine(exports.Path, "Pack", "Gone")));
        Assert.True(Directory.Exists(Path.Combine(exports.Path, "Pack", "Kept")));
    }

    [Fact]
    public async Task APackOfOnlyFailedModsIsNotLeftBehind()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        Mod first = await TestMod.Factory.Create("First").UploadAndCommitAsync(host);
        Mod second = await TestMod.Factory.Create("Second").UploadAndCommitAsync(host);
        using HttpResponseMessage firstDelete = await host.SendAsync(new ApiContract.Requests.Mods.DeleteModRequest(first.Id));
        using HttpResponseMessage secondDelete = await host.SendAsync(new ApiContract.Requests.Mods.DeleteModRequest(second.Id));

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [first, second], exports.Path, "Empty pack");

        Assert.All(summary.Results, result => Assert.Equal(ModExportOutcome.Failed, result.Outcome));
        Assert.False(Directory.Exists(Path.Combine(exports.Path, "Empty pack")));
    }

    [Fact]
    public async Task NamesThatComeOutTheSameInAPackGetANumber()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        // Named after the upload: a test mod's file paths come from its name, and a game path takes no colon.
        Mod colon = await TestMod.Factory.Create("Ark Royal one").UploadAndCommitAsync(host);
        Mod underscore = await TestMod.Factory.Create("Ark Royal two").UploadAndCommitAsync(host);
        colon.Name = "Ark: Royal";
        underscore.Name = "Ark_ Royal";

        await CreateService(host).ExportAsync(CreateApi(host), [colon, underscore], exports.Path, "Carriers");

        Assert.Equal(["Ark_ Royal", "Ark_ Royal (2)"], GetDirectoryNames(Path.Combine(exports.Path, "Carriers")));
    }

    [Fact]
    public async Task AModNamedLikeAWindowsDeviceIsExportedUnderAnotherName()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        Mod mod = await TestMod.Factory.Create("Con").UploadAndCommitAsync(host);

        ModExportSummary summary = await CreateService(host).ExportAsync(CreateApi(host), [mod], exports.Path, string.Empty);

        Assert.Equal(ModExportOutcome.Exported, Assert.Single(summary.Results).Outcome);
        Assert.Equal(["Con_"], GetDirectoryNames(exports.Path));
    }

    [Fact]
    public async Task SaysBeforehandWhyAnExportWouldNotStart()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory exports = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        ModExportService service = CreateService(host);
        List<Mod> mods = [new Mod { Name = "Atago" }, new Mod { Name = "Takao" }];
        Directory.CreateDirectory(Path.Combine(exports.Path, "Taken"));

        Assert.Equal(ModExportStatus.DirectoryUnwritable, service.FindRefusal(mods, Path.Combine(exports.Path, "missing"), "Pack"));
        Assert.Equal(ModExportStatus.DirectoryUnwritable, service.FindRefusal(mods, ".", "Pack"));
        Assert.Equal(ModExportStatus.DirectoryExists, service.FindRefusal(mods, exports.Path, "Taken"));
        Assert.Null(service.FindRefusal(mods, exports.Path, "Free"));
    }

    private static List<string?> GetDirectoryNames(string directory)
    {
        IEnumerable<string?> names =
            from path in Directory.GetDirectories(directory)
            orderby path
            select Path.GetFileName(path);

        return names.ToList();
    }

    private ModExportService CreateService(ApiTestHost host)
    {
        EventBus eventBus = new EventBus(null, exception => throw exception);

        return new ModExportService(
            new ModDownloadClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client))),
            new ModMetadataFileWriter(),
            new ProgressService(eventBus),
            _modDirectoryLayout);
    }

    // The in-process Api, as the discovery would have found it.
    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
